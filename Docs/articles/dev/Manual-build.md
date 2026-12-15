---
uid: a_develop_manual_build
---

# Manual build

This article describes how you can manually build the library from sources. Just follow the steps below:

1. Select the branch you want to build sources from (_master_ or _develop_).
2. Download sources with any method you want:
    * via `Code` → `Download ZIP` button on GitHub, then extract archive; or
    * `git clone https://github.com/melanchall/drywetmidi.git`; or
    * somehow else.

If you want to build full version of the library (see steps below to build [nativeless version](xref:a_develop_nativeless)):

3. Download native binaries required to work with Multimedia API:
    * for _master_ branch take _DryWetMIDI.<release_number>-bin-native.zip_ archive from [Releases](https://github.com/melanchall/drywetmidi/releases) (<release_number> is the number of the library release you want to build);
    * for _develop_ branch download _DryWetMIDI.<release_number>-bin-native.zip_ from the _Artifacts_ section (the _Binaries_ artifact) of the latest successful run of the [Build library](https://github.com/melanchall/drywetmidi/actions/workflows/build-library.yml?query=branch%3Adevelop+is%3Asuccess) workflow on GitHub Actions.
4. Extract the archive and place extracted content in `<your_local_folder_with_repository>\Native` folder.

If you want to build [nativeless version](xref:a_develop_nativeless) of the library, skip two steps above and just use `DebugNativeless` or `ReleaseNativeless` build configuration.

Now you should be able to build the solution `<your_local_folder_with_repository>\Melanchall.DryWetMidi.slnx`. For build you can use any tool you want: `dotnet` CLI, Visual Studio, Rider and so on. The library uses "new" csproj format so your build tools should be modern enough.

_master_ branch contains code that the library releases are built on. _develop_ one is for current development so if you need the latest code, use this branch.

## Build configuration

There are six build configurations available:

* `Debug` – for development, debugging and testing. The library is not optimized and contains all debug information.
* `DebugNativeless` – the same as `Debug` but with native API cut out. Use it to build nativeless version of the library.
* `Release` – for production. The library is optimized and does not contain debug information. It's the configuration used to build official releases.
* `ReleaseTest` – for running tests in release mode. The library is optimized and does not contain debug information. Additional tests are enabled in this configuration. Use it to run tests without generating additional files on your machine.
* `ReleaseTestFull` – for running tests in release mode with gathering additional information. The library is optimized and does not contain debug information.
* `ReleaseNativeless` – the same as `Release` but with native API cut out. Use it to build nativeless version of the library.