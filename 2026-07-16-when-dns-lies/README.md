# When DNS Lies: Understanding DNS Redirection, Hijacking, and Sinkholing

Code for [When DNS Lies: Understanding DNS Redirection, Hijacking, and Sinkholing](https://bytesavant.net/articles/when-dns-lies), published July 16, 2026.

A probe that asks the same DNS question several ways and compares the answers.

| File | What it is |
|---|---|
| `DnsProbe/DnsWire.cs` | A minimal DNS client over UDP that shows exactly what one server answers, with TTLs and flags, bypassing the Windows DNS cache and the hosts file. |
| `DnsProbe/ResolutionCheck.cs` | Asks the system resolver, each configured DNS server, and Cloudflare over HTTPS, compares the answers, and gives a verdict. |
| `DnsProbe/Program.cs` | The command line. |

## Run

```bash
dotnet run --project DnsProbe -- example.com www.internetbadguys.com
dotnet run --project DnsProbe -- chain example.com 1.1.1.1
dotnet run --project DnsProbe -- redirect http://github.com
```

The answers depend on your network and resolvers. `www.internetbadguys.com` is OpenDNS's test name: it is sinkholed only when you use OpenDNS.
