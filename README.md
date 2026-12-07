# Parcel Tare Spread Audit

Summarize tare variation in synthetic parcel batches and flag readings outside the configured allowance.

![Excerpt of the sample command output](docs/demo.webp)

## Run

Install the .NET 8 SDK and run these commands from the repository root.

```sh
dotnet build --nologo -c Release
dotnet bin/Release/net8.0/App.dll sample.json
```

Add `--summary` after the input path for a readable terminal report.

## Input and calculation

Provide `batches` with a unique `name`, target empty-package weight `expectedGrams`, and `allowanceGrams`. Each reading has an `id` that is unique within its batch and a `grams` value. All weights and allowances are nonnegative JSON numbers. The sample uses invented mailers, boxes, and readings.

Each batch reports its minimum, maximum, mean, and spread (maximum minus minimum). It lists readings whose absolute distance from the target is greater than the allowance. A reading exactly at either boundary passes. Empty batches have null summary statistics. Flagged readings retain the sign of their difference from the target.


## Verify

After building, run `python check.py` with Python 3.11 or newer.
The checks cover the sample, edge cases, and invalid inputs.
