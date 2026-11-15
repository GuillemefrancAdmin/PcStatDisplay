# Spec Delta

## ADDED Requirements

### Requirement: User restart right
Installing the service SHALL allow the Windows user it is installed for to query, start and stop this service without administrator rights. It SHALL NOT give that user any other right on the service, or give any right to other standard users.

#### Scenario: Installed user restarts the service
- **WHEN** the user the service was installed for runs `Restart-Service PcStatDisplaySensors` from a non-elevated PowerShell
- **THEN** the service stops and starts again without a UAC prompt

#### Scenario: User can't reconfigure the service
- **WHEN** that user, not elevated, tries to change the service's configuration or delete it
- **THEN** Windows denies access

#### Scenario: Another standard user
- **WHEN** a different standard user on the same PC tries to stop the service
- **THEN** Windows denies access
