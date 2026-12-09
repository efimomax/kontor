# Changelog

## Unreleased

- README in German and Russian, architecture diagram in three languages
- Security policy, contributing guide, issue templates, Dependabot

## 0.1.0-preview.1

First preview. Verified against recorded API responses; not yet tested against a live Lexware Office account.

- Client for all Lexware Office Public API endpoints on `api.lexware.io`
- Token-bucket rate limiting per API key, retries for 429 and transient gateway errors
- Mapping of legacy and regular error formats to typed exceptions
- String-backed enums that tolerate unknown values
- `ModifyAsync` for optimistic locking, async enumeration over paged listings
- Dependency injection and multi-tenant client factory
- Webhook signature verification and ASP.NET Core endpoint
- MCP server (stdio) with read tools, invoice drafts and a read-only mode
