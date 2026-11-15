# lm-studio-status Specification

## Purpose

Shows on the AI INFORMATION card which model LM Studio has loaded, and whether LM Studio is reachable, by querying its local REST API.

## Requirements

### Requirement: Loaded model display
The system SHALL query LM Studio's local API (`http://127.0.0.1:1234/api/v0/models`). It SHALL show the loaded LLM's identifier and quantization, formatted as `<model id>  ·  <quantization>`, in every "LM Studio model" secondary card placed on the panel (see `panel-card-layout`).

#### Scenario: Model loaded
- **WHEN** LM Studio reports model `gemma-4-26b-a4b-it` with `state` "loaded" and quantization `Q4_K_M`, and an "LM Studio model" card is placed
- **THEN** the card shows "gemma-4-26b-a4b-it  ·  Q4_K_M"

#### Scenario: Several models loaded
- **WHEN** more than one model reports `state` "loaded"
- **THEN** the card shows the first loaded model of type "llm" (or "vlm"), ignoring embedding models

#### Scenario: No card placed
- **WHEN** no "LM Studio model" card is on the panel
- **THEN** LM Studio is still polled at its usual cadence, so the card shows the current state as soon as it is placed

### Requirement: No model loaded state
The system SHALL show "No model loaded" on the MODEL line when LM Studio responds but no LLM has `state` "loaded".

#### Scenario: Model unloaded
- **WHEN** the user unloads the model in LM Studio
- **THEN** the MODEL line changes to "No model loaded" within one polling interval

### Requirement: Offline state
The system SHALL show "LM Studio offline" on the MODEL line when the API can't be reached, times out or returns an error. The rest of the panel MUST keep updating.

#### Scenario: LM Studio closed
- **WHEN** LM Studio is not running
- **THEN** the MODEL line shows "LM Studio offline", and sensor readings keep refreshing

#### Scenario: LM Studio started later
- **GIVEN** the MODEL line shows "LM Studio offline"
- **WHEN** LM Studio starts and loads a model
- **THEN** the MODEL line shows that model within one polling interval

### Requirement: Polling cadence
The system SHALL poll LM Studio no more often than every 5 seconds, with a request timeout of 2 seconds or less.

#### Scenario: Slow server
- **WHEN** the LM Studio API does not respond within 2 s
- **THEN** that poll counts as offline and the next poll happens on schedule
