# Folio's inner services trust the Web BFF to name the user

The Web BFF is a cookie BFF: it holds the OIDC tokens in its session cookie, and Folio's inner services never see the cookie or the tokens. The BFF names the signed-in user to each inner service in the `X-Folio-Subject` header, and the services trust that header without checking it.

Forwarding the access token, and validating it in every service, was the alternative. It adds token validation and issuer configuration to every service. The cost is that the trust boundary is the network: anyone who can reach an inner service can act as any user. The acceptance profile pins inner services' host ports for the suites, so this holds only for a test deployment.
