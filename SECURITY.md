# Security Policy

## Reporting a Vulnerability

If you discover a security vulnerability in Landscape Text Enhancer, please report it responsibly:

1. **Do not** open a public issue
2. Email the maintainers directly or use GitHub's private vulnerability reporting feature
3. Include a detailed description of the vulnerability
4. Provide steps to reproduce if possible

We will respond within 48 hours and work with you to understand and address the issue.

## Supported Versions

| Version | Supported          |
| ------- | ------------------ |
| Latest  | Yes                |

## Security Considerations

### API Keys

- Never commit API keys to the repository
- Use `.env` for local development (gitignored by default)
- In production, use environment variables from your hosting provider

### Input Validation

All user inputs are validated before processing. The enhancement pipeline enforces:
- **32KB body limit** at the Kestrel level
- **PII detection** via source-generated regexes with 100ms timeout (email, phone, SSN) — rejects before the LLM call
- **Output validation** post-LLM: rejects responses containing leaked PII or prompt content

## Container Security

All Docker containers run with hardened security defaults:

- **Non-root users** on all containers (`appuser` for nginx, `app` for .NET)
- **`no-new-privileges:true`** prevents privilege escalation via setuid/setgid binaries
- **`cap_drop: ALL`** drops all Linux capabilities
- **Read-only filesystems** where possible (nginx) with writable tmpfs for temp dirs
- **Alpine variants** for supporting services — minimal attack surface
- **Official images only** — no community forks or unverified publishers
- **Rate limiting** at nginx — 10 requests/minute per IP for enhancement endpoints (prevents API budget exhaustion)

### Credentials That Must Never Be Committed

- `OPENAI_API_KEY`

The `.env` file is gitignored by default.

### Production Upgrade Path

| Current | Production Option | Benefit |
|---------|------------------|---------|
| `nginx:alpine` | Docker Hardened `nginx` | Near-zero CVEs, distroless, SLSA L3 provenance |
| Standard images | Docker Hardened Images (DHI) | Up to 95% smaller attack surface |

Additional production hardening: pin all images to SHA256 digests, add Docker network segmentation, enable TLS termination at nginx, add resource limits (`mem_limit`, `cpus`, `pids_limit`).

## Best Practices for Deployment

1. Use HTTPS in production
2. Configure security headers on your reverse proxy
3. Monitor OpenAI API usage and costs
4. Consider adding authentication for production use
