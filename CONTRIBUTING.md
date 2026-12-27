# Contributing

Thanks for helping keep **PGR Local Server (Android arm64)** clean, transparent, and useful for offline preservation.

## Ground Rules

- **No copyrighted game assets or binaries**: never commit `.apk`, `.xapk`, `.dll`, `.so`, `.db`, or extracted game resources.
- **No private signing keys**: scripts use either your own keystore or the public AOSP testkey via environment variables (`PGR_TESTKEY_DIR`).
- **Keep `HostControls` weaver-safe**: `src/HostEnhancer/HostControls.cs` is woven into an existing compiled assembly via Mono.Cecil (`PatchHost70`). Avoid nested types, lambdas/closures, `switch` on >= 7 strings, and array initializers of >= 3 value-type elements (to prevent `<PrivateImplementationDetails>` / `StaticArrayInitTypeSize`).
- **Verify before submitting**:
  - Run `python scripts/verify_700_apk.py` for `7.0.0` packaging changes.
  - Test UI/runtime changes on an Android emulator or device and confirm zero crashes/ANRs.

## Reporting Bugs

Use the [Bug Report](.github/ISSUE_TEMPLATE/bug_report.md) template and include:
- App version (`v7.0.0` or `v4.9.1`)
- Android version and device model
- Exact steps to reproduce and relevant logs (if available)
