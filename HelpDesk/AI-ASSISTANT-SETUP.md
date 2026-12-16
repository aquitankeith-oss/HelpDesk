# Phase 13 — Google Gemini AI Assistant Setup

The HelpDesk AI assistant uses Google's Gemini Developer API through the existing server-side typed HTTP client. No Gemini SDK or additional NuGet package is required.

## Create a Gemini API key

1. Open [Google AI Studio API Keys](https://aistudio.google.com/apikey).
2. Sign in and create or select a project that has Gemini API access.
3. Create an API key and keep it private.

The default model is `gemini-3.5-flash-lite`. Check the current model availability and free-tier limits in the [AI Studio rate limits dashboard](https://aistudio.google.com/docs/rate-limits). Free-tier eligibility and quotas can vary by project, region, and account; a free tier is not guaranteed for every account and is not unlimited.

## Development configuration

Run these commands from the HelpDesk project directory:

    dotnet user-secrets set "AiAssistant:Enabled" "true"
    dotnet user-secrets set "AiAssistant:ApiKey" "YOUR_GEMINI_API_KEY"
    dotnet user-secrets set "AiAssistant:Model" "gemini-3.5-flash-lite"
    dotnet user-secrets set "AiAssistant:TimeoutSeconds" "30"

AI remains disabled unless explicitly enabled and an API key is supplied.

To disable AI locally:

    dotnet user-secrets set "AiAssistant:Enabled" "false"

## Production configuration

Set these environment variables in the hosting provider's secret/configuration manager:

- AiAssistant__Enabled=true
- AiAssistant__ApiKey=<secret>
- AiAssistant__Model=gemini-3.5-flash-lite
- AiAssistant__TimeoutSeconds=30

Never commit API credentials or put them in appsettings files, source code, Razor views, or JavaScript.

## Provider and model

- Provider: Google Gemini Developer API
- Endpoint: POST https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent
- Default model: gemini-3.5-flash-lite
- Authentication: x-goog-api-key request header
- Output format: application/json with responseSchema
- Timeout: 30 seconds by default (configurable, bounded to 5–60 seconds)

The application validates the returned JSON again before displaying it. Schema-constrained output can still be factually incorrect and must be reviewed.

## Privacy

Only the ticket title, problem description, selected category, and a limited set of previous internal troubleshooting notes are sent. Obvious credential patterns, email addresses, phone numbers, and IPv4 addresses are redacted before transmission. Requester names, email fields, phone fields, user IDs, assignment details, and unrelated ticket history are not included.

Important: Google's Gemini API free-tier terms state that submitted content may be used to improve Google's products. Use synthetic or anonymized ticket examples for a school demonstration. Do not send real confidential support tickets, passwords, API keys, or sensitive employee records through a free-tier project. Review Google's current [Gemini API terms and data-use details](https://ai.google.dev/gemini-api/terms) before using real data.

## Free-tier limits and failure behavior

Free access is subject to model-specific request and token limits, and may not be available to every project or account. Check the AI Studio rate-limit dashboard and confirm that `gemini-3.5-flash-lite` is available to your project. HTTP errors, quota limits, timeouts, refusals, incomplete responses, and invalid model output return an unavailable result. Ticket creation and technician workflows continue to work without AI.

If the API returns HTTP 403, check whether your project is eligible for the free tier and whether the model is available to that project. If it returns HTTP 429, check the project's rate limits and wait for the quota window to reset. A 5xx response may indicate temporary provider capacity issues.

## Costs

The application does not require a paid subscription while your project has access to the free tier and stays within its current limits. Do not enable Google Cloud billing unless you intentionally choose to use paid API access.

 
## Conversational AI support chat

The authenticated workspace includes an **AI Support Chat** page for employees, technicians, and administrators. Users can ask follow-up questions in a conversational interface. The browser sends only the current message and up to eight recent conversation messages to Gemini. Conversation history is held temporarily in the page and is not saved to the HelpDesk database; it is cleared when the user starts a new chat or leaves the page.

The chat provides general IT troubleshooting guidance only. It does not search tickets or a company knowledge base, inspect the user's device, or perform ticket actions. Users should not enter passwords, verification codes, API keys, or confidential information. The server redacts common credential, email, phone, and IPv4 patterns before sending message text to Gemini. The existing per-user AI rate limit also applies to chat requests.
