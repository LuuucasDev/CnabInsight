<div align="center">

# 🧾 CnabInsight

**Validate Brazilian CNAB 240/400 bank files and get AI explanations of every error — in plain Portuguese.**

[![CI](https://github.com/LuuucasDev/CnabInsight/actions/workflows/ci.yml/badge.svg)](https://github.com/LuuucasDev/CnabInsight/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-10_LTS-512BD4?logo=dotnet)
![C#](https://img.shields.io/badge/C%23-14-239120?logo=csharp)
![Claude](https://img.shields.io/badge/AI-Claude_(Anthropic)-D97757)
![License](https://img.shields.io/badge/license-MIT-blue)

</div>

---

## The problem

Every Brazilian company that pays suppliers or issues *boletos* exchanges **CNAB** files with banks: fixed-width text files where a single misplaced character makes the bank reject the whole batch. When that happens, the operations team gets a cryptic return code and a developer has to open a 240-column file and count positions by hand.

**CnabInsight** turns that into a 2-second API call:

1. A **deterministic validation engine** checks the file against the FEBRABAN layout — field formats, record structure, batch totals, sequence numbers and CPF/CNPJ check digits.
2. **Claude** turns the findings into an explanation anyone can act on: *what is wrong, the likely cause, and how to fix it*.

> **Design principle:** the AI never decides whether a file is valid — rules do. The LLM only explains. This keeps results auditable and reproducible, which is non-negotiable in financial systems.

## ✨ Features

| | |
|---|---|
| 📐 **Two layouts** | CNAB 240 (FEBRABAN payments, segments A/B) and CNAB 400 (boleto remittance), auto-detected |
| 🔍 **20+ checks** | Line length, record types, numeric/date formats, required fields, layout constants, batch nesting, lot and record sequence, trailer counters, batch amount sums, CPF/CNPJ check digits, bank consistency, due dates |
| 🤖 **AI explanations** | Claude returns **structured output** (typed JSON), one explanation per problem group, ordered by fix priority |
| 🔒 **LGPD-aware** | Names, documents, accounts and addresses are masked **before** anything is sent to the LLM, and are never echoed back in API responses |
| 🛟 **Graceful degradation** | If the AI call fails or no API key is configured, a rule-based explainer answers instead — the endpoint never breaks |
| 💸 **Cost control** | Rate limiting per client on the AI endpoint; identical problems are grouped before reaching the model |
| 📊 **Observability** | OpenTelemetry instrumentation of LLM calls (latency, tokens) with sensitive data disabled |

## 🏗️ Architecture

```mermaid
flowchart LR
    Client([Client / ERP]) -->|multipart upload| API

    subgraph API["CnabInsight.Api — ASP.NET Core Minimal APIs"]
        E1["POST /validations"]
        E2["POST /validations/explain<br/><i>rate limited</i>"]
    end

    subgraph App["Application — pure C#, no I/O"]
        P[CnabParser<br/>layout auto-detect]
        R[Validation rules<br/>IValidationRule x7]
        M[ExplanationContext<br/>PII masking]
    end

    subgraph Infra["Infrastructure"]
        C[ClaudeIssueExplainer<br/>IChatClient + structured output]
        F[RuleBasedExplainer<br/>fallback / demo mode]
    end

    E1 --> P --> R
    E2 --> P
    R --> M --> C
    C -. on failure .-> F
    C <-->|Messages API| Claude[(Claude<br/>Anthropic)]
```

**Clean Architecture** with dependencies pointing inward:

```
src/
├── CnabInsight.Domain          # Layout specs (FEBRABAN positions), issues, CPF/CNPJ validation
├── CnabInsight.Application     # Parser, validation rules, explanation contracts — no framework deps
├── CnabInsight.Infrastructure  # Claude integration via Microsoft.Extensions.AI
└── CnabInsight.Api             # Minimal APIs, OpenAPI, rate limiting, ProblemDetails
tests/
├── CnabInsight.UnitTests       # Rules, parser, masking, explainers (LLM stubbed)
└── CnabInsight.IntegrationTests# Full HTTP pipeline with WebApplicationFactory
```

### Key design decisions

- **Layouts are data, not code.** Each record is declared as a list of `FieldSpec(name, start, length, type)` mirroring the bank manual, so adding a new bank layout means describing it, not writing a parser.
- **Rules are independent and composable** (`IValidationRule`). Each one is small, unit-tested in isolation and registered via DI.
- **Provider-agnostic AI.** The code depends on `Microsoft.Extensions.AI`'s `IChatClient`; the official Anthropic SDK plugs in with `AsIChatClient()`. Swapping models is a config change.
- **Typed LLM output.** `GetResponseAsync<Explanation>()` asks Claude for JSON matching a C# record (with `[Description]` attributes as instructions) — no fragile string parsing.

## 🚀 Getting started

### Run with Docker

```bash
git clone https://github.com/LuuucasDev/CnabInsight.git
cd CnabInsight
ANTHROPIC_API_KEY=sk-ant-...  docker compose up --build   # or omit the key for demo mode
```

Open **http://localhost:8080** for the interactive API reference (Scalar).

### Run with the .NET SDK

```bash
dotnet run --project src/CnabInsight.Api
# optional: enable Claude
dotnet user-secrets set "Anthropic:ApiKey" "sk-ant-..." --project src/CnabInsight.Api
```

> **No API key? No problem.** The app starts in *demo mode* and uses the rule-based explainer, so you can try every endpoint right away.

## 📡 API

| Method | Route | Description |
|---|---|---|
| `GET` | `/api/v1/layouts` | Supported layouts and record types |
| `POST` | `/api/v1/validations` | Validate a file (deterministic rules only) |
| `POST` | `/api/v1/validations/explain` | Validate + AI explanation |
| `GET` | `/health` | Health check |

### Example

```bash
curl -F "file=@samples/cnab240-with-errors.rem" http://localhost:8080/api/v1/validations/explain
```

```jsonc
{
  "report": {
    "layout": "CNAB 240 (FEBRABAN) — Pagamentos",
    "summary": { "lines": 10, "batches": 1, "details": 6, "totalAmount": 14745.57 },
    "issues": [
      { "code": "INVALID_DATE", "severity": "Error", "line": 5, "field": "PaymentDate", "start": 94, "length": 8,
        "message": "O campo PaymentDate (posições 94-101, Data do pagamento) não é uma data válida no formato DDMMAAAA.",
        "found": "31022026", "expected": "DDMMAAAA" },
      { "code": "BATCH_TOTAL", "severity": "Error", "line": 9, "field": "TotalAmount",
        "message": "A somatória dos valores no trailer do lote 0001 é 14,745.56, mas a soma dos segmentos A é 14,745.57." }
    ],
    "isValid": false, "errorCount": 4, "warningCount": 0
  },
  "explanation": {          // illustrative — wording varies per run
    "summary": "O arquivo será rejeitado: há uma data inexistente (31/02) e a somatória do lote está 1 centavo abaixo...",
    "items": [
      { "code": "BATCH_TOTAL", "lines": [9],
        "whatIsWrong": "O total informado no fim do lote não bate com a soma dos pagamentos.",
        "likelyCause": "Arredondamento em ponto flutuante ao somar valores com casas decimais.",
        "howToFix": "Some os valores em centavos (inteiros) e grave o resultado sem separador decimal." }
    ],
    "source": "claude"
  }
}
```

Sample files are in [`samples/`](samples): a valid CNAB 240, a CNAB 240 with four deliberate errors, and a valid CNAB 400.

## 🧪 Tests

```bash
dotnet test
```

28 tests covering every rule, the parser edge cases (EOF markers, blank lines, unknown layouts), PII masking, the Claude explainer (with a stubbed `IChatClient`, including the failure fallback) and the HTTP endpoints end-to-end. CI runs on every push via GitHub Actions.

## 🛠️ Tech stack

**.NET 10 (LTS)** · ASP.NET Core Minimal APIs · **Anthropic C# SDK** · **Microsoft.Extensions.AI** · OpenAPI + Scalar · Rate Limiting · OpenTelemetry · xUnit v3 · AwesomeAssertions · Docker · GitHub Actions · Central Package Management

## 🗺️ Roadmap

- [ ] Return files (*retorno*): explain bank rejection codes per segment
- [ ] More segments (J — boleto payment, O — utility bills) and bank-specific layouts
- [ ] Auto-fix suggestions as a corrected file download
- [ ] Web UI with field-level highlighting of the problematic positions

## 📄 License

MIT — see [LICENSE](LICENSE).

---

<div align="center">
Built by <a href="https://github.com/LuuucasDev">Lucas Alves</a> · Back-end engineer (C#/.NET, Python) with fintech experience in payments, PIX and CNAB
</div>
