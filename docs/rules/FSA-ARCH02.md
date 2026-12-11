# FSA-ARCH02

## Metadata
- **Severity:** Major
- **Message:** Dependencies must flow downwards
- **Related Rules:** FSA-ARCH01

## Qualified observation

A resolved typed module edge points toward an outer declared layer.
Infrastructure to API is an example. API to Infrastructure points inward.
An unknown layer carries no direction claim.

[Declared layers, evaluated graph and evidence](ARCHITECTURE_GRAPH_QUALIFICATION.md)
