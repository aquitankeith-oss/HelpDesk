# Phase 13 — Groq AI Assistant Setup

The AI assistant uses Groq's Responses API through the existing server-side typed HTTP client. No Groq SDK or additional NuGet package is required.

## Create a Groq API key

1. Open the [Groq Console](https://console.groq.com/).
2. Sign in and create an API key.
3. Copy the key and keep it private.

Groq provides a free API usage tier subject to model-specific rate limits and usage restrictions. Free access is not unlimited, and availability or limits may change. Check the current limits in the Groq Console before relying on it for a presentation or demonstration.

## Development configuration

Run these commands from the HelpDesk project directory:

    dotnet user-secrets set "AiAssistant:Enabled" "true"
    dotnet user-secrets set "AiAssistant:ApiKey" "YOUR_GROQ_API_KEY"
    dotnet user-secrets set "AiAssistant:Model" "openai/gpt-oss-20b"

AI remains disabled unless explicitly enabled and an API key is supplied.

To disable AI locally:

    dotnet user-secrets set "AiAssistant:Enabled" "false"

## Production configuration

Set these environment variables in the hosting provider's secret/configuration manager:

- AiAssistant__Enabled=true
- AiAssistant__ApiKey=<secret>
- AiAssistant__Model=openai/gpt-oss-20b
- AiAssistant__TimeoutSeconds=20

Never commit API credentials or put them in appsettings files, source code, Razor views, or JavaScript.

## Provider and model

- Provider: Groq
- Endpoint: POST https://api.groq.com/openai/v1/responses
- Default model: openai/gpt-oss-20b
- Output format: strict JSON Schema
- Response storage: store=false
- Timeout: 20 seconds by default (configurable, bounded to 5–60 seconds)

The selected model supports Groq Structured Outputs in strict mode. The application validates structured output again before displaying it. Schema-valid output can still be factually incorrect and must be reviewed.

## Privacy

Only the ticket title, problem description, selected category, and a limited set of previous internal troubleshooting notes are sent. Obvious credential patterns, email addresses, phone numbers, and IPv4 addresses are redacted before transmission. Requester names, email fields, phone fields, user IDs, assignment details, and unrelated ticket history are not included.

Review Groq's current privacy, data retention, and service terms before sending real employee ticket information. For a school demonstration, use synthetic or anonymized ticket examples and never include passwords, API keys, or confidential records.

## Free-tier limits and failure behavior

Groq free-tier usage is subject to rate limits that can vary by model and account. When a limit is reached, the API may reject requests until the limit resets. Missing configuration, HTTP errors, timeouts, refusals, incomplete responses, and invalid model output return an unavailable result. Ticket creation and technician workflows continue to work without AI.

## Costs

The application does not require a paid subscription to use Groq's free API tier while the account remains within its current free limits. If the project exceeds those limits or the free tier changes, check Groq's current pricing before enabling paid usage.
