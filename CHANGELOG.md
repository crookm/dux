# Changelog
All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [v0.0.3] - 2025-04-26
### :bug: Bug fixes
- [`8a0f467`](https://enduringtech.dev/matt/dux/commit/8a0f4678c5d98911208572725a0570d420a68957) - split-brain dispatcher registered with a scoped lifetime *(commit by [@matt](https://enduringtech.dev/matt))*


## [v0.0.2] - 2025-04-26
### :bug: Bug fixes
- [`8ad9f49`](https://enduringtech.dev/matt/dux/commit/8ad9f49c3467eb7525418555d26aac09f598b43c) - source generator not being included in package output *(commit by [@matt](https://enduringtech.dev/matt))*


## [v0.0.1] - 2025-04-26
### :sparkles: New features
- [`d69664e`](https://enduringtech.dev/matt/dux/commit/d69664e64da3524897d9d66806da01ded0dd306d) - add simpler extension method for dispatcher signature *(commit by [@matt](https://enduringtech.dev/matt))*
- [`1fb14bc`](https://enduringtech.dev/matt/dux/commit/1fb14bcd94b4ced8e97e92dce9fc3103b752ea30) - implement blazor tooling package *(commit by [@matt](https://enduringtech.dev/matt))*
- [`fc763c1`](https://enduringtech.dev/matt/dux/commit/fc763c10aad9d7b71364ff414ce56f6ae16de018) - state change events system *(commit by [@matt](https://enduringtech.dev/matt))*
- [`150ccc1`](https://enduringtech.dev/matt/dux/commit/150ccc1b6eee11207b229091364eacfc00aa17c3) - handle static reducers *(commit by [@matt](https://enduringtech.dev/matt))*
- [`cb665f7`](https://enduringtech.dev/matt/dux/commit/cb665f7886900d1d5cb5bc85db0eb739c0a22edf) - process actions in the background, optionally waiting for the dispatch to complete *(commit by [@matt](https://enduringtech.dev/matt))*
- [`6fee09f`](https://enduringtech.dev/matt/dux/commit/6fee09fa3679d4c7df6be19c0478b2194a8b34d1) - make use of `ValueTask` *(commit by [@matt](https://enduringtech.dev/matt))*
- [`db0f4b1`](https://enduringtech.dev/matt/dux/commit/db0f4b14bd73c54f6bf9bc79b87502c7a762cdb6) - implement the base redux system *(commit by [@matt](https://enduringtech.dev/matt))*

### :bug: Bug fixes
- [`38134a6`](https://enduringtech.dev/matt/dux/commit/38134a6e6dad7778e2656d2bcc253ed6aa57c19d) - generated code with effects not compiling *(commit by [@matt](https://enduringtech.dev/matt))*

### :white_check_mark: Tests
- [`4682044`](https://enduringtech.dev/matt/dux/commit/468204428b200f658af8a4eef0ad518c8dbef4d0) - *perf*: add benchmark for dispatching many events *(commit by [@matt](https://enduringtech.dev/matt))*
- [`ef381e9`](https://enduringtech.dev/matt/dux/commit/ef381e99ce61505b968bc45359aad7f93a03245b) - *perf*: implement benchmark test *(commit by [@matt](https://enduringtech.dev/matt))*

### :wrench: Chores
- [`cdc3620`](https://enduringtech.dev/matt/dux/commit/cdc3620695ae2b5a013efea42ba41347871dea61) - use better name for dependency injection registration *(commit by [@matt](https://enduringtech.dev/matt))*
- [`f5394bd`](https://enduringtech.dev/matt/dux/commit/f5394bdd61f655e166b701e3d655559e1a7975f4) - flatten abstractions project directory structure *(commit by [@matt](https://enduringtech.dev/matt))*
- [`6cda77d`](https://enduringtech.dev/matt/dux/commit/6cda77d5d2b50f4fab1226591e58d1aa1eebd778) - correct generated source hint name for consistency *(commit by [@matt](https://enduringtech.dev/matt))*
- [`3754b2c`](https://enduringtech.dev/matt/dux/commit/3754b2c6dcf4a619c7e316ac5683beac2ce5978f) - add roslyn debug launchSettings.json *(commit by [@matt](https://enduringtech.dev/matt))*


[v0.0.1]: https://enduringtech.dev/matt/dux/compare/v0.0.0...v0.0.1
[v0.0.2]: https://enduringtech.dev/matt/dux/compare/v0.0.1...v0.0.2
[v0.0.3]: https://enduringtech.dev/matt/dux/compare/v0.0.2...v0.0.3
