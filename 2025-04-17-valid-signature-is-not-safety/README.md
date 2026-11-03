# A Valid Digital Signature Does Not Mean an Application Is Safe

Code for [A Valid Digital Signature Does Not Mean an Application Is Safe](https://bytesavant.net/articles/valid-signature-is-not-safety), published April 17, 2025.

The article's code blocks, compiled as a project. Each file holds one code block exactly as published. This is design-level code for an endpoint agent: it compiles, but it is not a complete program.

| File | What it is |
|---|---|
| `SignatureTrust/Authenticode.cs` | A WinVerifyTrust wrapper: verifies the file while holding it open against writes, then reports the status and the signer. |
| `SignatureTrust/PublisherRule.cs` | A rule that matches publisher, product, and minimum version together. |

## Build

```bash
dotnet build SignatureTrust
```

Windows only.
