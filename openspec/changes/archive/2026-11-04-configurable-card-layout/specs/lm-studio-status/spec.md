# Spec Delta

## MODIFIED Requirements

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
