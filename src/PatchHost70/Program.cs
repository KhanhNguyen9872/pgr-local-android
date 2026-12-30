using Mono.Cecil;
using Mono.Cecil.Cil;

bool iconOnly491 = args.Length > 0 && args[0] == "--mode" && args.Length > 1 && args[1] == "491-icon-only";
int wrIdx = Array.IndexOf(args, "--work-root");
string workRoot = (wrIdx >= 0 && wrIdx + 1 < args.Length) ? args[wrIdx + 1] : (Environment.GetEnvironmentVariable("PGR_WORK_DIR") ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "work")));
string ascBin = Path.Combine(workRoot, @"InfiniteLoop\AscNet\bin\Release\net8.0");
string apkAsms = Path.Combine(workRoot, "apk_asms");
string outDir = Path.Combine(workRoot, "patched");
string enhancerDll = Path.Combine(workRoot, @"HostEnhancer\bin\Release\net8.0\HostEnhancer.dll");
string enhancer491Dll = Path.Combine(workRoot, @"HostEnhancer\bin\Release\net8.0-491\HostEnhancer.dll");
Directory.CreateDirectory(outDir);

var resolver = new DefaultAssemblyResolver();
resolver.AddSearchDirectory(ascBin);
resolver.AddSearchDirectory(apkAsms);

MethodReference? getPlayerMethod = null;
if (!iconOnly491)
{
    using var gameAsm = AssemblyDefinition.ReadAssembly(
        Path.Combine(ascBin, "AscNet.GameServer.dll"),
        new ReaderParameters { AssemblyResolver = resolver });

    var sessionType = gameAsm.MainModule.GetType("AscNet.GameServer.Session")
        ?? throw new InvalidOperationException("Session type not found in 7.0.0 AscNet.GameServer.dll");
    getPlayerMethod = sessionType.Methods.FirstOrDefault(m => m.Name == "get_player")
        ?? throw new InvalidOperationException("Session::get_player() not found in 7.0.0 AscNet.GameServer.dll");
    Console.WriteLine($"[PatchHost70] Resolved target: {getPlayerMethod.FullName}");
}

static IEnumerable<TypeDefinition> AllTypes(IEnumerable<TypeDefinition> types)
{
    foreach (var t in types)
    {
        yield return t;
        foreach (var nt in AllTypes(t.NestedTypes))
            yield return nt;
    }
}

static void WeaveHostControls(ModuleDefinition targetMod, string enhancerPath, bool hookOtaPreload)
{
    using var srcAsm = AssemblyDefinition.ReadAssembly(enhancerPath);
    var srcType = srcAsm.MainModule.GetType("PgrPhoneHost.HostControls")
        ?? throw new InvalidOperationException("PgrPhoneHost.HostControls not found in HostEnhancer.dll");
    if (srcType.HasNestedTypes)
        throw new InvalidOperationException($"Expected HostControls to have 0 nested types, got {srcType.NestedTypes.Count}");

    TypeReference MapType(TypeReference tr)
    {
        if (tr is GenericParameter)
            return tr;
        if (tr is GenericInstanceType git)
        {
            var newGit = new GenericInstanceType(MapType(git.ElementType));
            foreach (var ga in git.GenericArguments)
                newGit.GenericArguments.Add(MapType(ga));
            return newGit;
        }
        if (tr is ArrayType at)
            return new ArrayType(MapType(at.ElementType), at.Rank);
        if (tr is ByReferenceType brt)
            return new ByReferenceType(MapType(brt.ElementType));
        if (tr is RequiredModifierType rmt)
            return new RequiredModifierType(MapType(rmt.ModifierType), MapType(rmt.ElementType));
        if (tr is OptionalModifierType omt)
            return new OptionalModifierType(MapType(omt.ModifierType), MapType(omt.ElementType));
        if (tr.FullName == srcType.FullName)
            return targetMod.GetType(srcType.FullName);
        if (tr.Scope is AssemblyNameReference anr && (anr.Name == "System.Runtime" || anr.Name == "System.Private.CoreLib"))
        {
            switch (tr.FullName)
            {
                case "System.Void": return targetMod.TypeSystem.Void;
                case "System.Boolean": return targetMod.TypeSystem.Boolean;
                case "System.Char": return targetMod.TypeSystem.Char;
                case "System.SByte": return targetMod.TypeSystem.SByte;
                case "System.Byte": return targetMod.TypeSystem.Byte;
                case "System.Int16": return targetMod.TypeSystem.Int16;
                case "System.UInt16": return targetMod.TypeSystem.UInt16;
                case "System.Int32": return targetMod.TypeSystem.Int32;
                case "System.UInt32": return targetMod.TypeSystem.UInt32;
                case "System.Int64": return targetMod.TypeSystem.Int64;
                case "System.UInt64": return targetMod.TypeSystem.UInt64;
                case "System.Single": return targetMod.TypeSystem.Single;
                case "System.Double": return targetMod.TypeSystem.Double;
                case "System.IntPtr": return targetMod.TypeSystem.IntPtr;
                case "System.UIntPtr": return targetMod.TypeSystem.UIntPtr;
                case "System.String": return targetMod.TypeSystem.String;
                case "System.Object": return targetMod.TypeSystem.Object;
                case "System.TypedReference": return targetMod.TypeSystem.TypedReference;
            }
            var coreRef = targetMod.AssemblyReferences.First(r => r.Name == "System.Private.CoreLib");
            var nr = new TypeReference(tr.Namespace, tr.Name, targetMod, coreRef, tr.IsValueType);
            if (tr.IsNested)
                nr.DeclaringType = MapType(tr.DeclaringType);
            return targetMod.ImportReference(nr);
        }
        return targetMod.ImportReference(tr);
    }

    // Remove existing HostControls if re-running
    var existing = targetMod.GetType("PgrPhoneHost.HostControls");
    if (existing != null)
        targetMod.Types.Remove(existing);

    var dstType = new TypeDefinition(srcType.Namespace, srcType.Name, srcType.Attributes, MapType(srcType.BaseType));
    targetMod.Types.Add(dstType);

    var fieldMap = new Dictionary<FieldDefinition, FieldDefinition>();
    foreach (var sf in srcType.Fields)
    {
        var df = new FieldDefinition(sf.Name, sf.Attributes, MapType(sf.FieldType));
        dstType.Fields.Add(df);
        fieldMap[sf] = df;
    }

    var methodMap = new Dictionary<MethodDefinition, MethodDefinition>();
    foreach (var sm in srcType.Methods)
    {
        var dm = new MethodDefinition(sm.Name, sm.Attributes, MapType(sm.ReturnType));
        foreach (var sp in sm.Parameters)
            dm.Parameters.Add(new ParameterDefinition(sp.Name, sp.Attributes, MapType(sp.ParameterType)));
        dstType.Methods.Add(dm);
        methodMap[sm] = dm;
    }

    FieldReference MapField(FieldReference fr)
    {
        if (fr.DeclaringType.FullName == srcType.FullName && fieldMap.TryGetValue(fr.Resolve(), out var mapped))
            return mapped;
        var dt = MapType(fr.DeclaringType);
        return new FieldReference(fr.Name, MapType(fr.FieldType), dt);
    }

    MethodReference MapMethod(MethodReference mr)
    {
        if (mr.DeclaringType.FullName == srcType.FullName)
        {
            var resolved = mr.Resolve();
            if (resolved != null && methodMap.TryGetValue(resolved, out var mapped))
                return mapped;
        }
        var dt = MapType(mr.DeclaringType);
        var nmr = new MethodReference(mr.Name, MapType(mr.ReturnType), dt)
        {
            HasThis = mr.HasThis,
            ExplicitThis = mr.ExplicitThis,
            CallingConvention = mr.CallingConvention,
        };
        foreach (var gp in mr.GenericParameters)
            nmr.GenericParameters.Add(new GenericParameter(gp.Name, nmr));
        foreach (var p in mr.Parameters)
            nmr.Parameters.Add(new ParameterDefinition(p.Name, p.Attributes, p.ParameterType is GenericParameter ? p.ParameterType : MapType(p.ParameterType)));
        if (mr is GenericInstanceMethod gim)
        {
            var ngim = new GenericInstanceMethod(MapMethod(gim.ElementMethod));
            foreach (var ga in gim.GenericArguments)
                ngim.GenericArguments.Add(MapType(ga));
            return ngim;
        }
        return targetMod.ImportReference(nmr);
    }

    foreach (var (sm, dm) in methodMap)
    {
        if (!sm.HasBody) continue;
        dm.Body.InitLocals = sm.Body.InitLocals;
        var varMap = new Dictionary<VariableDefinition, VariableDefinition>();
        foreach (var sv in sm.Body.Variables)
        {
            var dv = new VariableDefinition(MapType(sv.VariableType));
            dm.Body.Variables.Add(dv);
            varMap[sv] = dv;
        }

        var insMap = new Dictionary<Instruction, Instruction>();
        var il = dm.Body.GetILProcessor();
        foreach (var si in sm.Body.Instructions)
        {
            Instruction di;
            if (si.Operand == null)
                di = il.Create(si.OpCode);
            else if (si.Operand is TypeReference tr)
                di = il.Create(si.OpCode, MapType(tr));
            else if (si.Operand is FieldReference fr)
                di = il.Create(si.OpCode, MapField(fr));
            else if (si.Operand is MethodReference mr)
                di = il.Create(si.OpCode, MapMethod(mr));
            else if (si.Operand is VariableDefinition vd)
                di = il.Create(si.OpCode, varMap[vd]);
            else if (si.Operand is ParameterDefinition pd)
                di = il.Create(si.OpCode, dm.Parameters[pd.Index]);
            else if (si.Operand is Instruction || si.Operand is Instruction[])
                di = il.Create(OpCodes.Nop); // patched in pass 2
            else if (si.Operand is string s)
                di = il.Create(si.OpCode, s);
            else if (si.Operand is sbyte sb)
                di = il.Create(si.OpCode, sb);
            else if (si.Operand is byte b)
                di = il.Create(si.OpCode, b);
            else if (si.Operand is int iv)
                di = il.Create(si.OpCode, iv);
            else if (si.Operand is long lv)
                di = il.Create(si.OpCode, lv);
            else if (si.Operand is float fv)
                di = il.Create(si.OpCode, fv);
            else if (si.Operand is double dv2)
                di = il.Create(si.OpCode, dv2);
            else
                throw new NotSupportedException($"Unsupported IL operand: {si.Operand.GetType().FullName}");
            dm.Body.Instructions.Add(di);
            insMap[si] = di;
        }

        // Pass 2: restore opcode and fix branch targets
        foreach (var (si, di) in insMap)
        {
            if (si.Operand is Instruction target)
            {
                di.OpCode = si.OpCode;
                di.Operand = insMap[target];
            }
            else if (si.Operand is Instruction[] targets)
            {
                di.OpCode = si.OpCode;
                di.Operand = targets.Select(t => insMap[t]).ToArray();
            }
        }

        foreach (var seh in sm.Body.ExceptionHandlers)
        {
            var deh = new ExceptionHandler(seh.HandlerType)
            {
                TryStart = seh.TryStart != null ? insMap[seh.TryStart] : null,
                TryEnd = seh.TryEnd != null ? insMap[seh.TryEnd] : null,
                HandlerStart = seh.HandlerStart != null ? insMap[seh.HandlerStart] : null,
                HandlerEnd = seh.HandlerEnd != null ? insMap[seh.HandlerEnd] : null,
                FilterStart = seh.FilterStart != null ? insMap[seh.FilterStart] : null,
                CatchType = seh.CatchType != null ? MapType(seh.CatchType) : null,
            };
            dm.Body.ExceptionHandlers.Add(deh);
        }
    }

    // Remove any accidental HostEnhancer assembly ref
    var badRefs = targetMod.AssemblyReferences.Where(r => r.Name == "HostEnhancer" || r.Name == "System.Runtime").ToList();
    foreach (var br in badRefs)
        targetMod.AssemblyReferences.Remove(br);

    // Wire 4 hooks into MainActivity and LocalServerService
    var mIsHidden = dstType.Methods.First(m => m.Name == "IsOverlayHidden");
    var mHideAll = dstType.Methods.First(m => m.Name == "HideAllOverlays");
    var mUpdateStatus = dstType.Methods.First(m => m.Name == "UpdateStatusView");
    var mAttach = dstType.Methods.First(m => m.Name == "AttachControls");
    var mAttachSaveManager = dstType.Methods.First(m => m.Name == "AttachSaveManager");

    void PrependOverlayGuard(TypeDefinition type, string methodName)
    {
        var m = type.Methods.First(x => x.Name == methodName);
        var origFirst = m.Body.Instructions[0];
        var il = m.Body.GetILProcessor();
        var iCall = il.Create(OpCodes.Call, mIsHidden);
        var iBr = il.Create(OpCodes.Brfalse_S, origFirst);
        var iHide = il.Create(OpCodes.Call, mHideAll);
        var iRet = il.Create(OpCodes.Ret);
        il.InsertBefore(origFirst, iCall);
        il.InsertBefore(origFirst, iBr);
        il.InsertBefore(origFirst, iHide);
        il.InsertBefore(origFirst, iRet);
        // Ensure exception handler TryStart stays on origFirst (guard runs outside try)
        Console.WriteLine($"  [Weave] Added overlay guard to {type.Name}::{methodName}");
    }

    var mainAct = targetMod.GetType("PgrPhoneHost.MainActivity")
        ?? throw new InvalidOperationException("MainActivity not found");
    var localSvc = targetMod.GetType("PgrPhoneHost.LocalServerService")
        ?? throw new InvalidOperationException("LocalServerService not found");

    PrependOverlayGuard(mainAct, "EnsureKeepAliveBubble");
    PrependOverlayGuard(localSvc, "EnsureOverlay");

    // Hook LocalServerService::OnStartCommand -> HostControls::HandleUpdateInstallCallback(this, intent)
    {
        var mOnStart = localSvc.Methods.First(x => x.Name == "OnStartCommand");
        var mCallback = dstType.Methods.First(m => m.Name == "HandleUpdateInstallCallback");
        var origFirst = mOnStart.Body.Instructions[0];
        var il = mOnStart.Body.GetILProcessor();
        il.InsertBefore(origFirst, il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(origFirst, il.Create(OpCodes.Ldarg_1));
        il.InsertBefore(origFirst, il.Create(OpCodes.Call, mCallback));
        Console.WriteLine("  [Weave] Hooked LocalServerService::OnStartCommand -> HandleUpdateInstallCallback");
    }

    // Hook LocalServerService::OnCreate (7.0.0 only) -> replace Bridge::Start(object) with HostControls::StartBridgeOrFetchCore(object)
    // Hook LocalServerService::OnDestroy (7.0.0 only) -> prepend StopP2PSidecar() and replace Server.Instance.Stop() with StopGameServerIfLoaded()
    if (hookOtaPreload)
    {
        var mOnCreate = localSvc.Methods.First(x => x.Name == "OnCreate");
        var mStartOrFetch = dstType.Methods.First(m => m.Name == "StartBridgeOrFetchCore");
        int bridgeStartReplaced = 0;
        for (int i = 0; i < mOnCreate.Body.Instructions.Count; i++)
        {
            var ins = mOnCreate.Body.Instructions[i];
            if (ins.OpCode == OpCodes.Call && ins.Operand is MethodReference mr
                && mr.DeclaringType.FullName == "PgrRuntime.Bridge" && mr.Name == "Start")
            {
                ins.Operand = mStartOrFetch;
                bridgeStartReplaced++;
            }
        }
        if (bridgeStartReplaced != 1)
            throw new InvalidOperationException($"Expected exactly 1 Bridge::Start call in LocalServerService::OnCreate, got {bridgeStartReplaced}");
        Console.WriteLine("  [Weave] Replaced Bridge::Start -> HostControls::StartBridgeOrFetchCore in LocalServerService::OnCreate");

        var mOnDestroy = localSvc.Methods.First(x => x.Name == "OnDestroy");
        var mStopP2P = dstType.Methods.First(m => m.Name == "StopP2PSidecar");
        var mStopServer = dstType.Methods.First(m => m.Name == "StopGameServerIfLoaded");
        var dFirst = mOnDestroy.Body.Instructions[0];
        var dil = mOnDestroy.Body.GetILProcessor();
        dil.InsertBefore(dFirst, dil.Create(OpCodes.Call, mStopP2P));

        int stopReplaced = 0;
        var dIns = mOnDestroy.Body.Instructions;
        for (int i = 0; i + 1 < dIns.Count; i++)
        {
            if (dIns[i].OpCode == OpCodes.Call && dIns[i].Operand is MethodReference mr1
                && mr1.DeclaringType.FullName == "AscNet.GameServer.Server" && mr1.Name == "get_Instance"
                && dIns[i + 1].OpCode == OpCodes.Callvirt && dIns[i + 1].Operand is MethodReference mr2
                && mr2.DeclaringType.FullName == "AscNet.GameServer.Server" && mr2.Name == "Stop")
            {
                dIns[i].OpCode = OpCodes.Call;
                dIns[i].Operand = mStopServer;
                dIns[i + 1].OpCode = OpCodes.Nop;
                dIns[i + 1].Operand = null;
                stopReplaced++;
            }
        }
        if (stopReplaced != 1)
            throw new InvalidOperationException($"Expected exactly 1 Server.Instance.Stop() in LocalServerService::OnDestroy, got {stopReplaced}");
        Console.WriteLine("  [Weave] Hooked LocalServerService::OnDestroy -> StopP2PSidecar + StopGameServerIfLoaded");
    }

    // Replace MainActivity::UpdateStatus body
    {
        var m = mainAct.Methods.First(x => x.Name == "UpdateStatus");
        var statusField = mainAct.Fields.First(f => f.Name == "statusText");
        m.Body.Instructions.Clear();
        m.Body.Variables.Clear();
        m.Body.ExceptionHandlers.Clear();
        var il = m.Body.GetILProcessor();
        var iRet = il.Create(OpCodes.Ret);
        il.Append(il.Create(OpCodes.Ldarg_0));
        il.Append(il.Create(OpCodes.Ldfld, statusField));
        il.Append(il.Create(OpCodes.Brfalse_S, iRet));
        il.Append(il.Create(OpCodes.Ldarg_0));
        il.Append(il.Create(OpCodes.Ldarg_0));
        il.Append(il.Create(OpCodes.Ldfld, statusField));
        il.Append(il.Create(OpCodes.Call, mUpdateStatus));
        il.Append(iRet);
        Console.WriteLine("  [Weave] Replaced MainActivity::UpdateStatus");
    }

    // Hook MainActivity::BuildLayout to attach Stop Server + Hide Floating Button + Resource CDN card
    {
        var m = mainAct.Methods.First(x => x.Name == "BuildLayout");
        var statusField = mainAct.Fields.First(f => f.Name == "statusText");
        var linearLayoutType = targetMod.ImportReference(mainAct.Fields.First(f => f.Name == "root_holder").FieldType);
        var statusCardVar = new VariableDefinition(linearLayoutType);
        m.Body.Variables.Add(statusCardVar);
        var il = m.Body.GetILProcessor();

        // Find `ldstr "Server Status"` -> `call MainActivity::Card`
        int serverCardCallIdx = -1;
        int refreshAddIdx = -1;
        for (int i = 0; i < m.Body.Instructions.Count; i++)
        {
            var ins = m.Body.Instructions[i];
            if (serverCardCallIdx < 0 && ins.OpCode == OpCodes.Ldstr && (string)ins.Operand == "Server Status")
            {
                if (m.Body.Instructions[i + 1].OpCode == OpCodes.Call &&
                    ((MethodReference)m.Body.Instructions[i + 1].Operand).Name == "Card")
                    serverCardCallIdx = i + 1;
            }
            if (serverCardCallIdx >= 0 && refreshAddIdx < 0 && ins.OpCode == OpCodes.Ldstr && (string)ins.Operand == "Refresh Status")
            {
                for (int j = i + 1; j < m.Body.Instructions.Count; j++)
                {
                    if (m.Body.Instructions[j].OpCode == OpCodes.Callvirt &&
                        ((MethodReference)m.Body.Instructions[j].Operand).Name == "AddView")
                    {
                        refreshAddIdx = j;
                        break;
                    }
                }
            }
        }
        if (serverCardCallIdx < 0 || refreshAddIdx < 0)
            throw new InvalidOperationException($"Failed to locate BuildLayout anchors: card={serverCardCallIdx}, refreshAdd={refreshAddIdx}");

        var afterRefreshAdd = m.Body.Instructions[refreshAddIdx + 1];
        var afterCardCall = m.Body.Instructions[serverCardCallIdx + 1];
        il.InsertBefore(afterCardCall, il.Create(OpCodes.Dup));
        il.InsertBefore(afterCardCall, il.Create(OpCodes.Stloc, statusCardVar));

        il.InsertBefore(afterRefreshAdd, il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(afterRefreshAdd, il.Create(OpCodes.Ldloc_0));
        il.InsertBefore(afterRefreshAdd, il.Create(OpCodes.Ldloc, statusCardVar));
        il.InsertBefore(afterRefreshAdd, il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(afterRefreshAdd, il.Create(OpCodes.Ldfld, statusField));
        il.InsertBefore(afterRefreshAdd, il.Create(OpCodes.Call, mAttach));
        Console.WriteLine($"  [Weave] Hooked MainActivity::BuildLayout (cardIdx={serverCardCallIdx}, refreshAddIdx={refreshAddIdx}, var=V_{statusCardVar.Index})");

        int saveAttachReplacements = 0;
        for (int i = 0; i < m.Body.Instructions.Count; i++)
        {
            var ins = m.Body.Instructions[i];
            if (ins.OpCode == OpCodes.Call && ins.Operand is MethodReference mr
                && mr.DeclaringType.FullName == "PgrRuntime.SaveControls" && mr.Name == "Attach")
            {
                ins.Operand = mAttachSaveManager;
                saveAttachReplacements++;
            }
        }
        if (saveAttachReplacements != 1)
            throw new InvalidOperationException($"Expected exactly 1 SaveControls::Attach call in BuildLayout, got {saveAttachReplacements}");
        Console.WriteLine("  [Weave] Hooked SaveControls::Attach -> HostControls::AttachSaveManager");
    }

    Console.WriteLine($"[Weave] HostControls woven cleanly ({dstType.Fields.Count} fields, {dstType.Methods.Count} methods)");
}

void PatchDll(string fileName, bool patchReadyMarker, string? outFileName = null, bool onlyIcon = false)
{
    string inPath = Path.Combine(apkAsms, fileName);
    string outPath = Path.Combine(outDir, outFileName ?? fileName);

    using var asm = AssemblyDefinition.ReadAssembly(inPath, new ReaderParameters { AssemblyResolver = resolver, ReadWrite = false });
    var module = asm.MainModule;
    var importedGetPlayer = (!onlyIcon && getPlayerMethod != null) ? module.ImportReference(getPlayerMethod) : null;

    int fieldReplacements = 0;
    int readyReplacements = 0;
    int verReplacements = 0;
    int iconReplacements = 0;

    foreach (var type in AllTypes(module.Types))
    {
        foreach (var method in type.Methods)
        {
            if (!method.HasBody) continue;
            var il = method.Body.Instructions;
            for (int i = 0; i < il.Count; i++)
            {
                var ins = il[i];
                if (!onlyIcon && importedGetPlayer != null && ins.OpCode == OpCodes.Ldfld && ins.Operand is FieldReference fr
                    && fr.Name == "player" && fr.DeclaringType.FullName == "AscNet.GameServer.Session")
                {
                    ins.OpCode = OpCodes.Callvirt;
                    ins.Operand = importedGetPlayer;
                    fieldReplacements++;
                    Console.WriteLine($"  [{fileName}] Ldfld->Callvirt in {method.FullName} (IL_{ins.Offset:x4})");
                }
                else if (!patchReadyMarker && ins.OpCode == OpCodes.Ldc_I4 && ins.Operand is int resId && resId == 0x7f030000)
                {
                    ins.Operand = 0x7f010000;
                    iconReplacements++;
                    Console.WriteLine($"  [{fileName}] Ldc_I4 0x7f030000->0x7f010000 in {method.FullName} (IL_{ins.Offset:x4})");
                }
                else if (!onlyIcon && patchReadyMarker && ins.OpCode == OpCodes.Ldstr && ins.Operand is string s)
                {
                    if (s == ".ready-vb")
                    {
                        ins.Operand = ".ready-v73";
                        readyReplacements++;
                        Console.WriteLine($"  [{fileName}] Ldstr '.ready-vb'->'.ready-v73' in {method.FullName}");
                    }
                    else if (s == "4.9.1" && type.FullName.Contains("Bridge") && method.Name.Contains("MoveNext"))
                    {
                        ins.Operand = "7.0.0";
                        verReplacements++;
                        Console.WriteLine($"  [{fileName}] Ldstr '4.9.1'->'7.0.0' in {method.FullName}");
                    }
                }
            }

            // Disable all logging inside 7.0.0 PgrRuntime.dll and PgrPhoneHost.dll
            if (!onlyIcon && patchReadyMarker)
            {
                if (type.FullName.Contains("AndroidLog") && method.Name == "WriteLine")
                {
                    method.Body.Instructions.Clear();
                    method.Body.Variables.Clear();
                    method.Body.ExceptionHandlers.Clear();
                    method.Body.GetILProcessor().Append(Instruction.Create(OpCodes.Ret));
                    Console.WriteLine($"  [{fileName}] Silenced {method.FullName}");
                    continue;
                }
                for (int i = 0; i < il.Count; i++)
                {
                    var ins = il[i];
                    if (ins.OpCode == OpCodes.Ldstr && (string)ins.Operand == "ASCNET_FILE_LOG"
                        && i + 1 < il.Count && il[i + 1].OpCode == OpCodes.Ldstr && (string)il[i + 1].Operand == "1")
                    {
                        il[i + 1].Operand = "0";
                        Console.WriteLine($"  [{fileName}] Disabled ASCNET_FILE_LOG in {method.FullName}");
                    }
                    else if (ins.OpCode == OpCodes.Call && ins.Operand is MethodReference logMr
                        && logMr.DeclaringType.FullName == "Android.Util.Log"
                        && (logMr.Name == "Info" || logMr.Name == "Warn" || logMr.Name == "Error" || logMr.Name == "Debug"))
                    {
                        var proc = method.Body.GetILProcessor();
                        for (int p = 0; p < logMr.Parameters.Count; p++)
                            proc.InsertBefore(ins, proc.Create(OpCodes.Pop));
                        ins.OpCode = OpCodes.Ldc_I4_0;
                        ins.Operand = null;
                        Console.WriteLine($"  [{fileName}] Silenced Android.Util.Log::{logMr.Name} in {method.FullName}");
                    }
                }
            }
            if (!onlyIcon && !patchReadyMarker && type.FullName == "PgrPhoneHost.LocalServerService" && method.Name == "Trace")
            {
                method.Body.Instructions.Clear();
                method.Body.Variables.Clear();
                method.Body.ExceptionHandlers.Clear();
                method.Body.GetILProcessor().Append(Instruction.Create(OpCodes.Ret));
                Console.WriteLine($"  [{fileName}] Silenced {method.FullName}");
                continue;
            }
        }
    }

    if (patchReadyMarker && readyReplacements != 1)
        throw new InvalidOperationException($"Expected exactly 1 '.ready-vb' replacement in {fileName}, got {readyReplacements}");
    if (!patchReadyMarker && iconReplacements != 2)
        throw new InvalidOperationException($"Expected exactly 2 notification icon replacements (0x7f030000->0x7f010000) in {fileName}, got {iconReplacements}");

    if (!patchReadyMarker)
    {
        WeaveHostControls(module, onlyIcon ? enhancer491Dll : enhancerDll, hookOtaPreload: !onlyIcon);
    }

    asm.Write(outPath);
    Console.WriteLine($"[PatchHost70] Wrote {outPath} ({new FileInfo(outPath).Length} B) | ldfld={fieldReplacements}, ready={readyReplacements}, ver={verReplacements}, icon={iconReplacements}");
}

static void WriteEmptyStubAssemblies(string stubDir)
{
    Directory.CreateDirectory(stubDir);
    string[] names = new[]
    {
        "AscNet.Logging",
        "AscNet.Common",
        "AscNet.GameServer",
        "AscNet.SDKServer",
        "AscNet",
    };
    foreach (var name in names)
    {
        using var stub = AssemblyDefinition.CreateAssembly(
            new AssemblyNameDefinition(name, new Version(1, 0, 0, 0)),
            name + ".dll",
            ModuleKind.Dll);
        string p = Path.Combine(stubDir, name + ".dll");
        stub.Write(p);
        Console.WriteLine($"[PatchHost70] Wrote stub {p} ({new FileInfo(p).Length} B)");
    }
}

if (iconOnly491)
{
    PatchDll("PgrPhoneHost.dll", patchReadyMarker: false, outFileName: "PgrPhoneHost_491.dll", onlyIcon: true);
}
else
{
    WriteEmptyStubAssemblies(Path.Combine(outDir, "stubs"));
    PatchDll("PgrRuntime.dll", patchReadyMarker: true);
    PatchDll("PgrPhoneHost.dll", patchReadyMarker: false);
}
