---
name: Performance Issue
about: Report a performance problem or degradation
title: '[PERFORMANCE] '
labels: ['performance', 'needs-triage']
assignees: ''
---

## Performance Issue Description

<!-- Provide a clear description of the performance problem -->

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
- [ ] Database
- [ ] Cache (Redis)
- [ ] Message Queue (RabbitMQ)
- [ ] Frontend
- [ ] Infrastructure

---

## Environment

<!-- Mark the environment where the issue occurs -->

- [ ] Development
- [ ] Staging
- [ ] Production
- [ ] Load Testing

---

## Performance Metrics

### Current Performance

- **Response Time:** [e.g., 5000ms]
- **Throughput:** [e.g., 10 req/s]
- **Error Rate:** [e.g., 5%]
- **CPU Usage:** [e.g., 80%]
- **Memory Usage:** [e.g., 4GB / 8GB]
- **Database Query Time:** [e.g., 2000ms]

### Expected Performance

- **Response Time:** [e.g., 200ms]
- **Throughput:** [e.g., 100 req/s]
- **Error Rate:** [e.g., <0.1%]
- **CPU Usage:** [e.g., <50%]
- **Memory Usage:** [e.g., <4GB]
- **Database Query Time:** [e.g., <100ms]

### Performance Degradation

- **When did it start:** [e.g., 2024-01-15 14:30 UTC]
- **Degradation pattern:** [e.g., Gradual, Sudden, Periodic]
- **Affected time periods:** [e.g., Peak hours 9-11 AM]

---

## Steps to Reproduce

<!-- Provide steps to reproduce the performance issue -->

1.
2.
3.

---

## Load Conditions

<!-- Describe the load conditions when the issue occurs -->

- **Concurrent Users:** [e.g., 1000]
- **Request Rate:** [e.g., 500 req/s]
- **Data Volume:** [e.g., 1M records]
- **Time of Day:** [e.g., Peak hours]

---

## Evidence

### Performance Graphs/Charts

<!-- Include screenshots from monitoring tools (Grafana, Datadog, etc.) -->

### Profiling Results

<!-- Include profiler output if available -->

```
Paste profiling results here
```

### Slow Query Logs

<!-- Include slow query logs if database related -->

```sql
-- Slow queries
```

### Application Logs

<!-- Include relevant application logs -->

```
Paste logs here
```

---

## Root Cause Analysis

<!-- If you have investigated, share your findings -->

### Suspected Cause

- [ ] N+1 Query Problem
- [ ] Missing Database Index
- [ ] Memory Leak
- [ ] Inefficient Algorithm
- [ ] Large Payload Size
- [ ] Missing Cache
- [ ] Synchronous Operations
- [ ] Resource Contention
- [ ] Third-party API Latency
- [ ] Other (specify below)

**Details:**

### Stack Traces/Flame Graphs

<!-- Include stack traces or flame graphs if available -->

---

## Impact Assessment

### Severity

- [ ] Critical - Service unavailable or severely degraded
- [ ] High - Significant performance degradation
- [ ] Medium - Noticeable slowdown
- [ ] Low - Minor performance issue

### User Impact

- **Users affected:** [e.g., All users, Specific region]
- **Business impact:** [e.g., Revenue loss, User churn]
- **SLA breach:** [Yes/No]

---

## Proposed Solution

<!-- Suggest potential solutions if you have ideas -->

### Optimization Ideas

1.
2.
3.

### Code Changes

```csharp
// Example optimized code
```

---

## Additional Context

### Recent Changes

<!-- Were there any recent changes that might have caused this? -->

- [ ] New deployment
- [ ] Traffic increase
- [ ] Data growth
- [ ] Configuration change
- [ ] Infrastructure change

**Details:**

### Related Issues

- Related to #
- Caused by #

---

## Checklist

- [ ] I have included performance metrics
- [ ] I have provided evidence (graphs, logs, profiles)
- [ ] I have identified the affected service(s)
- [ ] I have described the expected vs actual performance
- [ ] I have assessed the impact
- [ ] I have investigated potential causes
- [ ] I have suggested potential solutions

---

<!--
Thank you for reporting this performance issue!
Our team will investigate and work to optimize performance.
-->
