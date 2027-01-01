# Parked: Core140RemakeTests

`Core140RemakeTests.cs.txt` holds the eight offline tests of this spec (Cade's remake, core 1.4.0), byte for byte as they
were in `core\.tests\LivingLegends.Tests\Core140RemakeTests.cs` when spec `core-cade-kit` was split. The `.txt` keeps it
out of the build: `modkit build test` needs every test in that project to pass, and these can't pass in a 1.3.0 build
(their Docs test pins core 1.4.0).

When core 1.4.0 is the release now:

1. Move it back to `core\.tests\LivingLegends.Tests\Core140RemakeTests.cs`, unchanged.
2. `modkit spec run --thread core-cade-remake`: all eight exist and fail on assertions.
3. `modkit spec ready --thread core-cade-remake`, then Marshall's approval.

Its header comment still names `core-cade-kit` part 2; that is the old home of these rules (now rules 1 to 13 here).
It uses helpers from `CoreShapeKit.cs`, which stays in the test project.
