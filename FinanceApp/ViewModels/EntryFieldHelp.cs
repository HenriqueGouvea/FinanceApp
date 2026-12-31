using FinanceApp.Converters;
using FinanceApp.Models;
using System.Globalization;

namespace FinanceApp.ViewModels;

/// <summary>
/// The texts behind the entry page's "?" buttons, written for someone who has never used a finance app.
/// </summary>
public static class EntryFieldHelp
{
    private const string LockedTip = "Depois de salvo, isto não muda mais. Se escolheu errado, exclua o lançamento e crie outro.";

    /// <param name="recurrence">The one picked, or null while none is: it decides what the amount means.</param>
    public static FieldHelp For(EntryField field, FinancialEntryType entryType, RecurrenceType? recurrence)
    {
        var isIncome = entryType == FinancialEntryType.Income;

        return field switch
        {
            EntryField.Description => new("✏️", "Descrição",
                "O nome do lançamento, do jeito que você vai reconhecer na lista do mês.")
            {
                Items = isIncome
                    ? [new("💼", "Exemplos", "Salário, Aluguel recebido, Venda da bicicleta.")]
                    : [new("🛒", "Exemplos", "Conta de luz, Aluguel, Mercado, Tênis novo.")]
            },

            EntryField.EntryType => new("↕️", "Despesa ou receita?",
                "Diz se o dinheiro sai do seu bolso ou entra nele.")
            {
                Items =
                [
                    new("💸", "Despesa", "Dinheiro que sai: aluguel, mercado, conta de luz, uma compra."),
                    new("💰", "Receita", "Dinheiro que entra: salário, um trabalho extra, aluguel que você recebe.")
                ],
                Tip = LockedTip
            },

            EntryField.Recurrence => new("🔁", "Recorrência",
                "Com que frequência este lançamento acontece. O app já o coloca nos próximos meses para você.")
            {
                Items =
                [
                    new("1️⃣", LabelOf(RecurrenceType.OneTime), "Acontece uma vez só, neste mês. Ex.: um presente, um conserto."),
                    new("📅", LabelOf(RecurrenceType.Recurrent), "Repete todos os meses, sem data para acabar. Ex.: aluguel, internet, salário."),
                    new("🧩", LabelOf(RecurrenceType.Installments), "Dividida em um número certo de meses e depois acaba. Ex.: geladeira em 10x."),
                    new("🎆", LabelOf(RecurrenceType.Annual), "Volta todo ano, na mesma época. Ex.: IPVA, IPTU, 13º salário.")
                ],
                Tip = LockedTip
            },

            EntryField.Installments => new("🧩", "Nº de parcelas",
                "Em quantas vezes o valor foi dividido. Cada parcela aparece em um mês.")
            {
                Items = [new("🛍️", "Exemplo", "Uma compra em 10x: digite 10.")],
                Tip = "Conte todas as parcelas, inclusive as que já passaram."
            },

            EntryField.CurrentInstallment => new("📍", "Parcela atual",
                "Qual parcela cai neste mês. Serve para compras que começaram antes de você usar o app.")
            {
                Items =
                [
                    new("🆕", "Começa agora", "Deixe vazio: este mês é a 1ª parcela."),
                    new("⏳", "Já começou", "Se neste mês cai a 3ª de 10, digite 3.")
                ]
            },

            EntryField.AnnualInstallments => new("🎆", "Parcelas no ano",
                "Em quantas vezes você paga ou recebe este valor a cada ano.")
            {
                Items =
                [
                    new("1️⃣", "De uma vez só", "Deixe vazio. Ex.: IPVA à vista."),
                    new("🧩", "Em parcelas", "Digite quantas, até 12. Ex.: IPTU em 10x: digite 10 e elas caem em meses seguidos.")
                ]
            },

            EntryField.Amount => AmountHelp(recurrence),

            EntryField.Estimated => new("🎯", "Valor estimado",
                "Ligue quando você ainda não sabe o valor exato, porque ele muda de um mês para o outro.")
            {
                Items =
                [
                    new("💡", "Ligado", isIncome
                        ? "Comissões, trabalhos extras. O valor ganha um “±” na lista."
                        : "Conta de luz, água, mercado. O valor ganha um “±” na lista."),
                    new("🔒", "Desligado", isIncome
                        ? "O valor é sempre o mesmo, como um salário fixo."
                        : "O valor é sempre o mesmo, como aluguel ou internet.")
                ],
                Tip = isIncome
                    ? "Quando você tocar em “Receber”, o app pergunta o valor certo."
                    : "Quando você tocar em “Pagar”, o app pergunta o valor certo."
            },

            EntryField.PartialPayment => isIncome
                ? new("🪙", "Recebimento parcial", "Ligue quando o dinheiro chega aos poucos durante o mês, e não de uma vez.")
                {
                    Items = [new("🧾", "Exemplo", "Um serviço de R$ 1.000,00: você recebe R$ 400,00 hoje e o resto depois.")],
                    Tip = "Para registrar cada recebimento, segure o lançamento em “Início” e toque em “Receber parcial”."
                }
                : new("🪙", "Pagamento parcial", "Ligue quando você gasta aos poucos durante o mês, e não de uma vez.")
                {
                    Items = [new("🛒", "Exemplo", "Você planeja R$ 800,00 de mercado e registra cada compra. O app mostra quanto já gastou.")],
                    Tip = "Para registrar cada pagamento, segure o lançamento em “Início” e toque em “Pagar parcial”."
                },

            EntryField.PaymentSource => isIncome
                ? new("🏦", "Recebido em", "A conta em que o dinheiro cai.")
                {
                    Tip = "Não sabe ainda? Deixe “Escolher ao pagar ou receber” e o app pergunta na hora."
                }
                : new("💳", "Pago com", "De onde sai o dinheiro desta despesa.")
                {
                    Items =
                    [
                        new("🏦", "Conta bancária", "Pix, débito, boleto ou débito automático."),
                        new("💳", "Cartão de crédito", "A despesa entra na fatura do cartão e vence junto com ela."),
                        new("🍽️", "Vale", "Vale-refeição ou vale-alimentação.")
                    ],
                    Tip = "Não sabe ainda? Deixe “Escolher ao pagar ou receber” e o app pergunta na hora."
                },

            EntryField.DueDay => isIncome
                ? new("🗓️", "Vencimento", "O dia do mês em que você espera receber.")
                {
                    Items = [new("💼", "Exemplo", "O salário cai no dia 5: escolha “Dia 5”.")],
                    Tip = "Não tem dia certo? Deixe “Sem vencimento”."
                }
                : new("🗓️", "Vencimento", "O último dia do mês para pagar sem atraso.")
                {
                    Items =
                    [
                        new("🧾", "Exemplo", "A conta de luz vence no dia 10: escolha “Dia 10”."),
                        new("💳", "No cartão de crédito", "Não precisa escolher: vale o dia em que a fatura vence.")
                    ],
                    Tip = "Não tem dia certo, como o mercado? Deixe “Sem vencimento”."
                },

            EntryField.Categories => new("🏷️", "Categorias",
                "Grupos que mostram, em “Relatórios”, para onde vai e de onde vem o seu dinheiro.")
            {
                Items =
                [
                    new("👆", "Uma ou mais", "Toque para escolher e toque de novo para tirar. A primeira escolhida é a principal e vira o ícone na lista."),
                    new("➕", "Faltou alguma?", "Crie as suas em “Categorias”, no menu do app.")
                ],
                Tip = "É opcional: você pode salvar sem escolher nenhuma."
            },

            EntryField.MonthPayments => isIncome
                ? new("📒", "Recebimentos neste mês", "O que você já recebeu deste lançamento no mês que está vendo. Os outros meses não mudam.")
                {
                    Tip = "Tocou no ✕ sem querer? O recebimento só é apagado quando você toca em “Salvar”."
                }
                : new("📒", "Pagamentos neste mês", "O que você já pagou deste lançamento no mês que está vendo. Os outros meses não mudam.")
                {
                    Tip = "Tocou no ✕ sem querer? O pagamento só é apagado quando você toca em “Salvar”."
                },

            EntryField.PaidAmount => isIncome
                ? new("✅", "Valor já recebido", "A soma do que já entrou neste mês. O app a calcula a partir dos recebimentos registrados.")
                {
                    Tip = "Só mude este valor para corrigir o total."
                }
                : new("✅", "Valor já pago", "A soma do que já saiu neste mês. O app a calcula a partir dos pagamentos registrados.")
                {
                    Tip = "Só mude este valor para corrigir o total."
                },

            _ => throw new ArgumentOutOfRangeException(nameof(field), field, null)
        };
    }

    private static FieldHelp AmountHelp(RecurrenceType? recurrence)
    {
        var title = (string)RecurrenceTypeToAmountLabelConverter.Instance.Convert(recurrence, typeof(string), null, CultureInfo.CurrentCulture)!;
        const string typingTip = "Digite só os números, começando pelos centavos: 1 5 0 0 vira R$ 15,00.";

        return recurrence switch
        {
            RecurrenceType.Installments => new("💵", title, "Quanto custa uma parcela, e não a compra inteira.")
            {
                Items = [new("🛍️", "Exemplo", "R$ 1.000,00 em 10x sem juros: digite R$ 100,00. O app mostra o total.")],
                Tip = typingTip
            },
            RecurrenceType.Annual => new("💵", title, "O valor do ano, se for de uma vez só, ou o de cada parcela, se for dividido.")
            {
                Items = [new("🏠", "Exemplo", "IPTU de R$ 1.200,00 em 10x: digite R$ 120,00.")],
                Tip = typingTip
            },
            RecurrenceType.Recurrent => new("💵", title, "O valor que se repete a cada mês.") { Tip = typingTip },
            _ => new("💵", title, "O valor inteiro deste lançamento.") { Tip = typingTip }
        };
    }

    // The same names the recurrence picker shows.
    private static string LabelOf(RecurrenceType recurrence) =>
        (string)RecurrenceTypeToLabelConverter.Instance.Convert(recurrence, typeof(string), null, CultureInfo.CurrentCulture)!;
}
