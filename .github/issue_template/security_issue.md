---
name: Security Issue (Non-Critical)
about: Report a non-critical security concern or improvement
title: '[SECURITY] '
labels: ['security', 'needs-triage']
assignees: ''
---

<!--
⚠️ IMPORTANT - READ THIS FIRST ⚠️

If you have discovered a CRITICAL SECURITY VULNERABILITY:
- DO NOT create a public issue
- DO NOT disclose details publicly
- Please use GitHub Security Advisories for private disclosure:
  https://github.com/your-org/maas-platform/security/advisories/new

This template is for NON-CRITICAL security improvements, hardening suggestions,
and security-related questions.
-->

## Security Concern Description

<!-- Provide a clear description of the security concern -->

---

## Type of Security Issue

<!-- Select the type of security concern -->

- [ ] Security Hardening
- [ ] Security Best Practice
- [ ] Dependency Vulnerability (Low/Medium severity)
- [ ] Configuration Improvement
- [ ] Documentation Gap
- [ ] Compliance Requirement
- [ ] Security Feature Request
- [ ] Other (specify below)

---

## Affected Service/Component

<!-- Select the affected service(s) -->

- [ ] Booking Service
- [ ] User Service
- [ ] Payment Service
- [ ] Notification Service
- [ ] Routing Service
- [ ] Geocoding Service
- [ ] Realtime Service
- [ ] Data Ingestor
- [ ] API Gateway
- [ ] Authentication/Authorization
- [ ] Database
- [ ] Infrastructure
- [ ] CI/CD Pipeline
- [ ] Docker Images
- [ ] Kubernetes Configuration

---

## Current State

<!-- Describe the current security posture or configuration -->

---

## Recommended Improvement

<!-- Describe the recommended security improvement -->

---

## Risk Assessment

### Severity (if vulnerability)

- [ ] Low - Minimal risk, difficult to exploit
- [ ] Medium - Moderate risk, requires specific conditions
- [ ] High - Should use private disclosure instead
- [ ] Critical - Must use private disclosure instead

### CVSS Score (if applicable)

**Score:** [e.g., 4.5]

**Vector:** [e.g., CVSS:3.1/AV:N/AC:L/PR:N/UI:N/S:U/C:L/I:N/A:N]

### Exploitability

- [ ] Not exploitable
- [ ] Requires authentication
- [ ] Requires specific conditions
- [ ] Publicly known exploit exists

---

## Security Impact

<!-- Describe the security impact -->

### Confidentiality

- [ ] No impact
- [ ] Low - Limited information disclosure
- [ ] Medium - Sensitive data exposure
- [ ] High - Use private disclosure

### Integrity

- [ ] No impact
- [ ] Low - Limited data modification
- [ ] Medium - Significant data modification
- [ ] High - Use private disclosure

### Availability

- [ ] No impact
- [ ] Low - Minor service disruption
- [ ] Medium - Significant service disruption
- [ ] High - Use private disclosure

---

## Compliance Requirements

<!-- Is this related to compliance requirements? -->

- [ ] GDPR
- [ ] PCI DSS
- [ ] SOC 2
- [ ] HIPAA
- [ ] ISO 27001
- [ ] Other (specify below)

**Details:**

---

## Recommendations

### Immediate Actions

1.
2.
3.

### Long-term Improvements

1.
2.
3.

### Security Best Practices

-
-

---

## Implementation Plan

<!-- How should this security improvement be implemented? -->

### Code Changes

```csharp
// Example secure code
```

### Configuration Changes

```yaml
# Example secure configuration
```

### Infrastructure Changes

-
-

---

## Testing & Validation

<!-- How should this be tested and validated? -->

### Security Tests

- [ ] Penetration testing
- [ ] Security scanning
- [ ] Code review
- [ ] Compliance audit
- [ ] Other (specify)

### Validation Criteria

-
-

---

## References

<!-- Include relevant security references -->

### OWASP References

-
-

### CVE/CWE References

- CVE:
- CWE:

### Security Advisories

-
-

### Documentation

-
-

---

## Additional Context

<!-- Add any other context about the security concern -->

### Related Issues

- Related to #
- Fixes #

### Dependencies

<!-- Are there dependencies that need to be updated? -->

**Package:** [e.g., Microsoft.AspNetCore.Authentication]
**Current Version:** [e.g., 8.0.0]
**Fixed Version:** [e.g., 8.0.1]
**Severity:** [e.g., Medium]

---

## Disclosure Timeline (if vulnerability)

<!-- For vulnerabilities, suggest a disclosure timeline -->

- **Discovery Date:**
- **Vendor Notification:**
- **Fix Development:**
- **Public Disclosure:**

---

## Checklist

- [ ] This is NOT a critical security vulnerability (otherwise use private disclosure)
- [ ] I have assessed the risk level
- [ ] I have provided clear recommendations
- [ ] I have included relevant references
- [ ] I have suggested an implementation plan
- [ ] I have considered compliance requirements
- [ ] I have checked for related issues

---

<!--
Thank you for helping improve the security of the MaaS Platform!

Remember:
- Use private disclosure for critical vulnerabilities
- Follow responsible disclosure practices
- Never post sensitive information publicly
-->
