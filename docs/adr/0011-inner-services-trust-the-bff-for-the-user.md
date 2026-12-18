# Folio's inner services trust the Web BFF to name the user

The Web BFF is a cookie BFF: it holds the OIDC tokens in its session cookie, and Folio's inner services never see the cookie or the tokens. The BFF names the signed-in user to each inner service in the `X-Folio-Subject` header, and the services trust that header without checking it.

Forwarding the access token, and validating it in every service, was the alternative. It adds token validation and issuer configuration to every service. The cost is that the trust boundary is the network: anyone who can reach an inner service can act as any user. Folio is a demo SUT, so this is accepted. But the acceptance profile publishes the inner services' ports on the host for the suites, so there anything on the host can reach them. [#100](https://github.com/LeeSanderson/Lamina/issues/100) tracks this.
