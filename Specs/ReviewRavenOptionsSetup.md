# RavenOptionsSetup Architecture Review

## Scope

Improve RavenOptionsSetup while preserving existing public behavior and API compatibility.

## Implementation Status

### Completed

- Removed shared mutable RavenOptions state.
- Captured each resolved RavenOptions instance in an instance-specific store delegate.
- Added RavenCertificateProvider and IRavenCertificateProvider.
- Added side-effect-free RavenOptionsValidator.
- Added ephemeral PFX key loading and private-key validation.
- Preserved relative and absolute certificate paths.
- Preserved external certificate files outside ContentRootPath.
- Aligned Microsoft.Extensions packages to 8.0.0.
- Added a net8 xUnit test project.

### Verification

- Solution build: passed.
- Test project: RavenDB.DependencyInjection.Tests.
- Test run: 16 passed, 0 failed.

## Certificate Behavior

- Precedence: supplied Certificate, CertFileBase64, CertFilePath, then no certificate.
- Relative CertFilePath values resolve against IHostEnvironment.ContentRootPath.
- Absolute paths remain absolute and external files are allowed.
- Library-loaded PFX certificates use EphemeralKeySet.
- Certificates without private keys are rejected.

## Validation

- RavenSettings must be configured.
- DatabaseName must not be null or whitespace.
- URLs must be present and use absolute HTTP or HTTPS addresses.
- Supplied certificates must contain private keys.
- Certificate I/O remains outside validation.

## Test Coverage

- Database-name and URL validation.
- Invalid and valid Base64 PFX certificates.
- Relative PFX paths and missing files.
- Base64-over-file precedence.
- Named-section binding and options isolation.
- Custom document-store factory preservation.

## Remaining Improvements

- Add absolute and external-path certificate tests.
- Add invalid password and public-only PFX tests.
- Add IOptionsMonitor named-option concurrency tests.
- Add initialization-hook ordering and failure tests.
- Add singleton and certificate lifetime/disposal tests.
- Analyze public API compatibility before removing public properties.

## Acceptance Criteria

- Named options do not share or overwrite setup state.
- Invalid required settings are reported clearly.
- Relative and absolute certificate paths work.
- External certificate files remain supported.
- Library certificates require private keys.
- Solution build and unit tests pass.
