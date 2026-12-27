# Dual Install Guide (Keep Official Game + Offline Version)

Because the offline client keeps the original package name (`com.kurogame.gplay.punishing.grayraven.en`), Android will not install it directly alongside the Google Play version in the same user space.

## Option 1: Virtual Space / 64-bit Sandbox

1. Install a 64-bit (`arm64-v8a`) virtual space / sandbox app.
2. Inside the virtual space, install both `PGR_Local_Server_*_Global.apk` and `PGR_Global_*_arm64_Offline.apk` from [Releases](https://github.com/KhanhNguyen9872/pgr-local-android/releases).

## Option 2: Separate Android User / Work Profile

- Create a secondary user or Work Profile (**Shelter** / **Island**) and keep both apps inside that isolated profile so your main Google Play installation and account stay untouched.

> **Tip:** Both `PGR Local Server` and the offline game client must run inside the **same** profile / virtual space so `127.0.0.1` loopback connections work properly.
