# Lever Equilibrium Lab

Calculate torque about a pivot and find the force needed for equilibrium.

![Sample run from Lever Equilibrium Lab](docs/demo.webp)

## Run

Install .NET 8 SDK and runtime. Run these commands from the repository root.

```sh
dotnet build --nologo
dotnet bin/Debug/net8.0/App.dll sample.json
```

Replace `sample.json` with a JSON file following the same structure. The app prints a JSON report to standard output.

Loads are [signed arm, signed force] pairs. The balance arm must be nonzero. Forces are assumed perpendicular to the lever.

Supply the optional JSON field `maxBalanceForce` to check whether the magnitude of the balance force fits a nonnegative limit. The `forceMargin` is the limit minus the required magnitude.

## Verify

Run `python check.py` with Python 3.11 or newer after the build step when applicable. The check verifies the bundled scenario and covers valid and invalid inputs and the optional report fields.
