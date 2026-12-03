---
uid: a_develop_project_health
---

# Project health

Here you can see the "health" of the project in terms of whether test pipelines are passed or not. First of all, we need to define two subsets of the library API:

* **Core API** – it's all API except Multimedia one; in other words, it's the API that is supported by .NET itself, so it can be run on any platform .NET Core / .NET supported.
* **Multimedia API** – it's platform-specific API. The list of the key classes can be found in the [Supported OS](xref:a_develop_supported_os) article.

## Main tests

**master**

[![Test Core API](https://github.com/melanchall/drywetmidi/actions/workflows/test-core.yml/badge.svg?branch=master)](https://github.com/melanchall/drywetmidi/actions/workflows/test-core.yml?query=branch%3Amaster)  
[![Test Multimedia API](https://github.com/melanchall/drywetmidi/actions/workflows/test-mmedia.yml/badge.svg?branch=master)](https://github.com/melanchall/drywetmidi/actions/workflows/test-mmedia.yml?query=branch%3Amaster)  

**develop**

[![Test Core API](https://github.com/melanchall/drywetmidi/actions/workflows/test-core.yml/badge.svg?branch=develop)](https://github.com/melanchall/drywetmidi/actions/workflows/test-core.yml?query=branch%3Adevelop)  
[![Test Multimedia API](https://github.com/melanchall/drywetmidi/actions/workflows/test-mmedia.yml/badge.svg?branch=develop)](https://github.com/melanchall/drywetmidi/actions/workflows/test-mmedia.yml?query=branch%3Adevelop)  

## Package integration

Package integration tests check that NuGet package installed in .NET applications of different types works as expected.

**master**

[![Test package integration](https://github.com/melanchall/drywetmidi/actions/workflows/test-package-integration.yml/badge.svg?branch=master)](https://github.com/melanchall/drywetmidi/actions/workflows/test-package-integration.yml?query=branch%3Amaster)  
[![Test nativeless package integration](https://github.com/melanchall/drywetmidi/actions/workflows/test-nativeless-package-integration.yml/badge.svg?branch=master)](https://github.com/melanchall/drywetmidi/actions/workflows/test-nativeless-package-integration.yml?query=branch%3Amaster)  
[![Test AOT package integration](https://github.com/melanchall/drywetmidi/actions/workflows/test-aot-package-integration.yml/badge.svg?branch=master)](https://github.com/melanchall/drywetmidi/actions/workflows/test-aot-package-integration.yml?query=branch%3Amaster)  

**develop**

[![Test package integration](https://github.com/melanchall/drywetmidi/actions/workflows/test-package-integration.yml/badge.svg?branch=develop)](https://github.com/melanchall/drywetmidi/actions/workflows/test-package-integration.yml?query=branch%3Adevelop)  
[![Test nativeless package integration](https://github.com/melanchall/drywetmidi/actions/workflows/test-nativeless-package-integration.yml/badge.svg?branch=develop)](https://github.com/melanchall/drywetmidi/actions/workflows/test-nativeless-package-integration.yml?query=branch%3Adevelop)  
[![Test AOT package integration](https://github.com/melanchall/drywetmidi/actions/workflows/test-aot-package-integration.yml/badge.svg?branch=develop)](https://github.com/melanchall/drywetmidi/actions/workflows/test-aot-package-integration.yml?query=branch%3Adevelop)
