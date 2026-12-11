# FSA-ARCH01

## Metadata
- **Severity:** Critical
- **Message:** Domain layer should not depend on Infrastructure
- **Related Rules:** FSA-ARCH02

## Qualified observation

A resolved typed expression in a Domain module directly references an
Infrastructure module in the evaluated graph. Review the ownership of the
dependency and the exposed behavior before extracting a domain port or
moving the operation to an adapter.

[Declared layers, evaluated graph and evidence](ARCHITECTURE_GRAPH_QUALIFICATION.md)
