# Android signing for Evergrove

The build workflow requires one repository Actions secret named EVERGROVE_ANDROID_SIGNING for Android only. It is a JSON object with fields keystore_base64, store_password, alias, key_password. Use the existing signing key if available; the public APK or certificate cannot recreate the private key. Do not commit the keystore or passwords to the repository. Keep an offline backup.

If the previous Unity Cloud APK used a different signing certificate, a new key cannot update that installed app in place. Back up your save before uninstalling; only the same signing certificate can preserve in-place updates.

The workflow preserves com.evergrove.unity.prototype, sets Android versionCode to 100000 + workflow run number, aligns and signs the APK, verifies the signer against the configured certificate, validates ZIP integrity, package name, version, ARM64 and alignment, then includes SHA256SUMS.txt, signature.txt and package.txt in the Android artifact. Windows builds are unchanged. Download the artifact ZIP and extract Evergrove.apk before installation.
