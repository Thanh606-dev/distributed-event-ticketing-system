\# EventBooking - Gateway Test Results



\## 1. Test Environment



\- Test date: 2026-12-04

\- Framework: .NET 10

\- IDE: Visual Studio 2026

\- Gateway: YARP 2.3.0

\- Gateway port: 5080

\- API instance 1 port: 5062

\- API instance 2 port: 5063

\- Load balancing policy: RoundRobin



\## 2. Active Health Check Configuration



\- Interval: 3 seconds

\- Timeout: 2 seconds

\- Failure threshold: 2 consecutive failures

\- Health endpoint: /health



\## 3. Test Results



| Scenario | Requests | Distribution | Result |

|---|---:|---|---|

| Round Robin | 10 | 5:5 | PASS |

| API instance failure | 10 | 0:10 | PASS |

| API instance recovery | 20 | 10:10 | PASS |



\## 4. Observed Process IDs



Before failure:

\- PID 14260: 5 requests

\- PID 968: 5 requests



After failure detection:

\- PID 14260: 10 requests



After restarting the failed API:

\- PID 14260: 10 requests

\- PID 21172: 10 requests



\## 5. Evaluation



The gateway distributed requests evenly between

two running API instances.



After detecting an unavailable instance, the

gateway routed requests to the remaining instance.



After the failed instance was restarted, the

gateway automatically restored load balancing.



\## 6. Limitations



\- Tests were performed on a local machine.

\- Requests were sent sequentially.

\- Failure detection latency was not measured.

\- Requests during the failure detection period

&#x20; were not evaluated.

\- Database and RabbitMQ recovery are not yet tested.



\## 7. Report Evidence



\- MC-010: Gateway failover test screenshot.

\- MC-011: Automatic recovery test screenshot.

