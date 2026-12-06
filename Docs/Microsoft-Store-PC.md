# Evergrove - Microsoft Store (PC only)

The separate Microsoft Store GDK workflow reuses the normal Unity Windows x64 build, then packages it using the public October 2026 GDK (MSIXVC2, .msixvc). No Xbox services, Android changes, or game model changes.

1. In Partner Center create a **GDK game**, reserve Evergrove, then open Game setup / Identity.
2. Run Actions > Build Evergrove (Microsoft Store GDK) on main. Enter exact Package/Identity/Name, Package/Identity/Publisher, PublisherDisplayName, Store ID and a package version ending in .0. Increase the version for later submissions.
3. Download the Evergrove-MicrosoftStore-MSIXVC artifact. Keep all package sidecars (including .ekb and validator logs if generated). Do not distribute development packages to players. The artifact is not an automatic Store submission; access to Actions artifacts depends on repository permissions/visibility.
4. Review shell images: put approved icon.png and optional 1920x1080 splash.png in store-art/ before the publication build; fallback uses the EXE icon and is not approved artwork.
5. On a Windows test machine enable developer mode and MSIXVC2 package testing; use wdapp install to test game launch, controls, saves, updates and uninstall. Review Submission Validator results. Submit the package through Partner Center, complete store listing and certification.

References:
- https://learn.microsoft.com/en-us/windows/apps/publish/whats-new-game-publishing
- https://learn.microsoft.com/en-us/gaming/gdk/docs/features/common/packaging/overviews/packaging-getting-started-for-pc-msixvc2?view=gdk-2610
- https://github.com/microsoft/GDK
- https://github.com/microsoft/winget-pkgs/blob/master/manifests/m/Microsoft/Gaming/GDK/2610.0.9661/Microsoft.Gaming.GDK.installer.yaml

This workflow needs a first successful run and installation test. It does not publish automatically.
