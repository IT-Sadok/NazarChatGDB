# Data Protection for saved connections

Database Service uses the stable application name `ChatGDB.DatabaseService` to protect connection strings. The same application name, key ring and key-encryption certificate must be available to every instance that needs to read the same saved connections. This does not transfer keys automatically between machines or environments. Keep development, test and production key rings separate.

## Local Windows development

When running in `Development` on Windows without explicit Data Protection settings, keys are persisted under the current user's local application data directory in `ChatGDB/DataProtectionKeys` and protected by Windows DPAPI for that user. The user profile and keys must persist across restarts. These DPAPI-protected keys are intended for the same Windows account and machine, not portable deployment.

## Other environments and deployment

Configure all three settings before starting the application:

- `DataProtection:KeyRingPath`: absolute path to a persistent, access-controlled directory outside the source repository. In containers, mount a persistent volume there.
- `DataProtection:CertificatePath`: absolute path to a PFX certificate containing a private key, provided securely outside the source repository.
- `DataProtection:CertificatePassword`: PFX password, provided through a secret store or environment configuration, not committed to Git.

Environment-variable names use double underscores: `DataProtection__KeyRingPath`, `DataProtection__CertificatePath` and `DataProtection__CertificatePassword`. If any setting is missing, the application refuses to use this configuration rather than silently persisting unprotected keys.

Configure directory permissions and back up the encrypted key ring and the certificate/private key separately and securely. Changing or losing the certificate or old keys can make previously saved connection strings unreadable. Certificate rotation and migration from the old application identity are not automatic. Do not copy production keys to development or commit key files, certificates or passwords.

## Existing connections

Connections protected before the stable application name was introduced use the previous application identity and may no longer be readable. No existing records are deleted or migrated automatically. For a test connection, create a new connection with the same database details. For real data, arrange a verified migration while the old keys and identity remain available; do not overwrite existing protected strings without a backup and explicit approval.
