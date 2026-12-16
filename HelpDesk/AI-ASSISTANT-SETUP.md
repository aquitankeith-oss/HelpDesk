# Phase 13 — OpenAI AI Assistant Setup

The AI assistant uses the OpenAI Responses API through a server-side typed HTTP client. No OpenAI SDK or additional NuGet package is required.

## Development configuration

Run these commands from the HelpDesk project directory:

    dotnet user-secrets set "AiAssistant:Enabled" "true"
    dotnet user-secrets set "AiAssistant:ApiKey" "YOUR_OPENAI_API_KEY"
    dotnet user-secrets set "AiAssistant:Model" "gpt-5.4-mini"

AI remains disabled unless explicitly enabled and an API key is supplied.

To disable AI locally:

    dotnet user-secrets set "AiAssistant:Enabled" "false"

## Production configuration

Set these environment variables in the hosting provider's secret/configuration manager:

- AiAssistant__Enabled=true
- AiAssistant__ApiKey=<secret>
- AiAssistant__Model=gpt-5.4-mini
- AiAssistant__TimeoutSeconds=20

Never commit API credentials or put them in appsettings files, source code, Razor views, or JavaScript.

## Provider and model

- Provider: OpenAI
- Endpoint: POST https://api.openai.com/v1/responses
- Default model: gpt-5.4-mini
- Output format: strict JSON Schema
- Response storage: store=false
- Timeout: 20 seconds by default (configurable, bounded to 5–60 seconds)

The application validates structured output again before displaying it. Schema-valid output can still be factually incorrect and must be reviewed.

## Privacy

Only the ticket title, problem description, selected category, and a limited set of previous internal troubleshooting notes are sent. Obvious credential patterns, email addresses, phone numbers, and IPv4 addresses are redacted before transmission. Requester names, email fields, phone fields, user IDs, assignment details, and unrelated ticket history are not included.

OpenAI states that API data is not used to train models by default. Setting store=false disables storage of the response object for later retrieval; it does not disable standard abuse-monitoring logs, which may retain customer content for up to 30 days unless the organization has an approved retention control. Review the provider's current data controls and your organization's requirements before sending real employee ticket information.

## Failure behavior

Missing configuration, HTTP errors, timeouts, refusals, incomplete responses, and invalid model output return an unavailable result. Ticket creation and technician workflows continue to work without AI.

## Costs

API usage is billed separately from ChatGPT subscriptions. Check current model pricing before production use and configure a usage budget or limit in the OpenAI platform project.
