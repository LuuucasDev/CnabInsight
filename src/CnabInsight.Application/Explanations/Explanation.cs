using System.ComponentModel;

namespace CnabInsight.Application.Explanations;

[Description("Explicação, em português do Brasil, dos problemas encontrados em um arquivo CNAB.")]
public sealed record Explanation(
    [property: Description("Resumo em 2 ou 3 frases: o arquivo será aceito pelo banco? Qual o problema principal?")] string Summary,
    [property: Description("Uma explicação por grupo de problemas, na ordem de prioridade de correção.")] IReadOnlyList<IssueExplanation> Items,
    [property: Description("Quem gerou a explicação: 'claude' ou 'rules'.")] string Source);

public sealed record IssueExplanation(
    [property: Description("Código do problema, exatamente como recebido (ex.: BATCH_TOTAL).")] string Code,
    [property: Description("Linhas afetadas.")] IReadOnlyList<int> Lines,
    [property: Description("O que está errado, em linguagem simples para quem não conhece o layout.")] string WhatIsWrong,
    [property: Description("Causa mais provável no sistema que gerou o arquivo.")] string LikelyCause,
    [property: Description("Como corrigir, de forma objetiva.")] string HowToFix);
