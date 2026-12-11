# WP6B offline rollback and package identity

The packet starts at integration merge
`d38982fc64007e4efb01ad02b20e8f63bc12cdc8`, tree
`558fef6f309fdb74ae3f83bd17f7b075decda8e6`. It uses the local package
versions `1.0.4-wp6b.1` and `1.0.4-wp6b.2`, built with a command-line
version property. The release version remains `1.0.4`.

## Frozen behavior

- The pinned SDK installed and uninstalled the tool from a repository
  manifest using a local feed. Uninstall restored the original manifest
  bytes. A clean cache with only the forward package available returned
  exit 1 when asked to install the older version.
- The installed forward DLL returned authoritative Pass while the
  caller supplied the older archive digest through
  `FSASSAY_PACKAGE_SHA256`. The two fixture DLL hashes differ and
  the command explicitly selected the forward DLL.
- The SDK installed the unsigned fixture with an altered ZIP comment.
  The installed DLL matched the original fixture while the raw archive
  digest differed.
- A direct verification returned authoritative Pass after the runner
  PDB was removed from an isolated install. The runtime could still
  execute the DLL.
- After the missing-package install, the prior Pass receipt remained
  readable with its original context pins. Its successful readback is
  evidence about the earlier run.

## Qualification boundary

`eng/qualify-offline-rollback.fsx` accepts a fixture plan and a new
output directory. The plan pins raw archive digests, package versions,
producer commits, the dependency feed and the consumer Git commit and
tree. Each stage starts with an empty tool directory and package cache.
The qualifier snapshots the verified archive into a private file-only
feed and compares the installed archive and every packaged payload file
before and after application verification.

The qualifier invokes the installed runner by its absolute DLL path and
records successful opens of both identified product DLLs. It validates
the fresh JSON and SARIF against the pinned package and consumer context.
An atomic file replacement selects each verified installation in order,
starting with the forward fixture, then the older fixture, then a fresh
installation of the forward fixture. Rejected transitions leave the
active selection in place and produce no new authority receipt.

The local smoke run executed 13 required tests at each of the three
stages. The first and last JSON and SARIF were byte-identical. Seven
negative transitions retained the original active selection and no
verifier invocation. The PR binds the full replay to the exact
candidate and includes the fixture plan, commands and original outputs.

The traced stages check install and restore for IP communication and
record the application's localhost test traffic. The first qualifier
run retained a restore that attempted to reach the unavailable loopback
proxy. The offline profile uses NuGet's cached certificate revocation
check for signed dependency packages. [NuGet revocation modes](https://learn.microsoft.com/en-us/nuget/reference/errors-and-warnings/nu3028)

The qualification covers the Linux SDK, the fixture archives and the
consumer in the evidence packet. Production signing, schema migration,
general report staging and broader dependency and security qualification
have separate work packets. [WP6A reproducibility dossier](WP5B_PACKAGE_REPRODUCIBILITY.md)
