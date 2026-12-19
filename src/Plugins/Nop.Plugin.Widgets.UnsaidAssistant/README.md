# UNSAID AI Shopping Assistant (v1.1 – Groq)

A chat assistant for the UNSAID Pâtisserie store. It answers in English, Arabic, Jordanian dialect and Arabizi, using only the store's live data.

## How it answers a message

```
Shopper types a message in the chat window
        │  (browser sends only: message, last 6 chat lines, ids of products shown last)
        ▼
/unsaid-assistant/ask  (UnsaidAssistantController)
        │ 1. rate limit: 6 messages/minute and 60/day per shopper
        ▼
AssistantService
        │ 2. understand: language, intent, flavour, occasion, budget, follow-ups   (Lexicon.cs)
        │ 3. pick matching products from the live catalog                          (StoreKnowledge.cs)
        │ 4. ask Groq:  openai/gpt-oss-120b  ──fails/slow/limit──▶  openai/gpt-oss-20b   (GroqClient.cs)
        │ 5. if both fail or no key: built-in offline answers (English/Arabic)
        ▼
reply + product cards (photo, price, link) + suggestion chips
```

## Files

| File | What it does |
|---|---|
| `Services/Lexicon.cs` | Dictionary of shopper words in English, Arabic, Jordanian and Arabizi (e.g. أصالحها, z3lane, حبيبتي, 7abibti, بدون سكر, ارخص). Each word maps to a meaning such as "apology", "chocolate" or "cheaper". It also reads budgets like "under 10 JOD", "أقل من ٥ دنانير" and "ta7t 5". |
| `Services/StoreKnowledge.cs` | Reads products, prices, stock, categories, photos, personalization options, delivery, payment methods and offers from nopCommerce, and caches them for 5 minutes. It reads orders only for the logged-in shopper. |
| `Services/AssistantService.cs` | The brain: understanding, product choice, the AI instructions (prompt) and the offline answers. |
| `Services/GroqClient.cs` | Calls Groq: primary model, then fallback. A model that hits its limit is skipped until Groq says to retry. Reads the API key from the server only. |
| `Services/RateLimiter.cs` | Stops one person or bot from using up the free Groq quota. |
| `Components/UnsaidAssistantViewComponent.cs` | The chat window design (HTML/CSS/JS). It keeps the conversation while you move between pages. |
| `Controllers/UnsaidAssistantAdminController.cs`, `Views/Configure.cshtml` | Admin settings: models, timeout and limits, plus whether a key was found. |

## Safety rules built in

- **The API key** lives only in the Windows environment variable `UNSAID_GROQ_API_KEY`. It is never in the code, the database, Git, the browser or the logs. This is a different name from Masterpiece's variable, so the projects can't share a key by accident.
- **The AI only sees** the few products that match the question, store policies and (only for order questions) the shopper's own order numbers and statuses. It never sees names, emails or addresses.
- **Orders** come from the logged-in account on the server. A shopper can't ask for someone else's orders.
- **Products the AI names** are checked against the real catalog before a card is shown, so it can't invent products.
- **Prompt injection:** the shopper's text is clearly marked as "customer question only", and the AI is told to ignore attempts to change its rules.
- **Groq usage:** only the two free models, reasoning set to "low", short replies and short history, to save free-tier tokens. It never switches to a paid service.

## Adding / changing the Groq key

See the step-by-step guide in the chat. In short: set the user environment variable `UNSAID_GROQ_API_KEY`, then check Admin → Configuration → Widgets → UNSAID AI shopping assistant → Configure. It should say "Groq API key: found".
