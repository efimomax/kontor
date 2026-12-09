# Contributing

Issues and pull requests are welcome.

## Before you start

- For larger changes, open an issue first so we can agree on the approach.
- The client follows the official [Lexware Office API documentation](https://developers.lexware.io/docs/).
  Please link the relevant section when you add or change an endpoint.

## Development

```bash
dotnet build
dotnet test
```

- Target frameworks: .NET 8 and .NET 10. Warnings are treated as errors.
- New behaviour needs a test. Tests use a fake HTTP handler and never call the real API.
- Never commit API keys, real customer data or invoices, not even in tests.

## Pull requests

- Keep a pull request focused on one change.
- Add a line to `CHANGELOG.md`.
- CI must be green.

By contributing you agree that your contribution is licensed under the MIT license of this project.
