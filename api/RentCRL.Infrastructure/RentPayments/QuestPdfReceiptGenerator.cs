using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RentCRL.Domain;
using RentCRL.Domain.RentPayments;
using System.Globalization;

namespace RentCRL.Infrastructure.RentPayments
{
    // Rent receipt following article 21 of French law no. 89-462 of 6 July 1989:
    // owner, tenant, property address, period, rent and charges shown separately, payment date.
    public class QuestPdfReceiptGenerator : IReceiptGenerator
    {
        private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");
        private const string Primary = "#1A237E";
        private const string Muted = "#605E5C";
        private const string Border = "#EDEBE9";

        static QuestPdfReceiptGenerator()
        {
            // Free for individuals and companies under 1M USD annual revenue
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public byte[] GenerateReceipt(RentReceipt receipt)
        {
            var signatory = receipt.OwnerRepresentativeName == null
                ? receipt.OwnerFullName
                : $"{receipt.OwnerRepresentativeName}, représentant {receipt.OwnerFullName}";

            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.DefaultTextStyle(style => style.FontSize(10).FontColor("#201F1E"));

                    page.Header().Column(header =>
                    {
                        header.Item().Text("Quittance de loyer").FontSize(22).SemiBold().FontColor(Primary);
                        header.Item().Text($"Période du {FormatDate(receipt.OccupancyStart)} au {FormatDate(receipt.OccupancyEnd)}")
                            .FontSize(11).FontColor(Muted);
                    });

                    page.Content().PaddingVertical(20).Column(content =>
                    {
                        content.Spacing(18);

                        content.Item().Row(row =>
                        {
                            row.Spacing(16);
                            row.RelativeItem().Element(PartyBox).Column(column =>
                            {
                                column.Item().Text("Bailleur").FontSize(9).FontColor(Muted);
                                column.Item().Text(receipt.OwnerFullName).SemiBold();
                                foreach (var line in AddressLines(receipt.OwnerAddress))
                                    column.Item().Text(line);
                                if (receipt.OwnerSiren != null)
                                    column.Item().PaddingTop(4).Text(FormatRegistration(receipt.OwnerSiren, receipt.OwnerTradeRegisterCity)).FontSize(9).FontColor(Muted);
                            });
                            row.RelativeItem().Element(PartyBox).Column(column =>
                            {
                                column.Item().Text("Locataire").FontSize(9).FontColor(Muted);
                                column.Item().Text(receipt.TenantFullName).SemiBold();
                            });
                        });

                        content.Item().Element(PartyBox).Column(column =>
                        {
                            column.Item().Text("Adresse du logement").FontSize(9).FontColor(Muted);
                            column.Item().Text(receipt.PropertyName).SemiBold();
                            foreach (var line in AddressLines(receipt.PropertyAddress))
                                column.Item().Text(line);
                        });

                        content.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn();
                                columns.ConstantColumn(120);
                            });

                            AmountRow(table, "Loyer hors charges", receipt.Rent);
                            AmountRow(table, "Provision pour charges", receipt.Charges);
                            AmountRow(table, "Total reçu", receipt.Total, isTotal: true);

                            if (receipt.FamilyAllowanceFundAmount > 0)
                            {
                                AmountRow(table, "dont aide au logement versée par la CAF", receipt.FamilyAllowanceFundAmount, isDetail: true);
                                AmountRow(table, "dont versé par le locataire", receipt.TenantAmount, isDetail: true);
                            }
                        });

                        content.Item().Text(text =>
                        {
                            text.Span($"Je soussigné(e) {signatory}, bailleur du logement désigné ci-dessus, déclare avoir reçu de ");
                            text.Span(receipt.TenantFullName).SemiBold();
                            text.Span($" la somme de {FormatCurrency(receipt.Total)} au titre du loyer et des charges pour la période du ");
                            text.Span($"{FormatDate(receipt.OccupancyStart)} au {FormatDate(receipt.OccupancyEnd)}");
                            text.Span(", et lui en donne quittance, sous réserve de tous mes droits.");
                        });

                        if (receipt.FamilyAllowanceFundAmount > 0)
                        {
                            content.Item().Text($"Cette somme comprend {FormatCurrency(receipt.FamilyAllowanceFundAmount)} versés directement par la caisse d'allocations familiales au titre de l'aide au logement.");
                        }

                        content.Item().Text($"Paiement reçu le {FormatDate(receipt.PaidAt)}.");

                        content.Item().PaddingTop(10).AlignRight().Column(signature =>
                        {
                            signature.Item().Text($"Fait à {receipt.OwnerAddress.City}, le {FormatDate(receipt.IssuedAt)}");
                            signature.Item().PaddingTop(4).Text(receipt.OwnerFullName).SemiBold();
                        });
                    });

                    page.Footer().Column(footer =>
                    {
                        footer.Item().BorderTop(1).BorderColor(Border).PaddingTop(8)
                            .Text("Cette quittance annule tous les reçus qui auraient pu être établis précédemment en cas de paiement partiel du montant ci-dessus. "
                                + "Quittance délivrée gratuitement conformément à l'article 21 de la loi n° 89-462 du 6 juillet 1989.")
                            .FontSize(8).FontColor(Muted);
                    });
                });
            }).GeneratePdf();
        }

        private static IContainer PartyBox(IContainer container)
        {
            return container.Border(1).BorderColor(Border).Padding(12);
        }

        private static void AmountRow(TableDescriptor table, string label, decimal amount, bool isTotal = false, bool isDetail = false)
        {
            var labelCell = table.Cell().BorderBottom(1).BorderColor(Border).PaddingVertical(6).PaddingLeft(isDetail ? 12 : 0);
            var amountCell = table.Cell().BorderBottom(1).BorderColor(Border).PaddingVertical(6).AlignRight();

            if (isTotal)
            {
                labelCell.Text(label).SemiBold();
                amountCell.Text(FormatCurrency(amount)).SemiBold();
            }
            else if (isDetail)
            {
                labelCell.Text(label).FontColor(Muted);
                amountCell.Text(FormatCurrency(amount)).FontColor(Muted);
            }
            else
            {
                labelCell.Text(label);
                amountCell.Text(FormatCurrency(amount));
            }
        }

        private static IEnumerable<string> AddressLines(Address address)
        {
            yield return address.Line1;

            if (!string.IsNullOrWhiteSpace(address.Line2))
                yield return address.Line2;

            yield return $"{address.PostalCode} {address.City}";
        }

        // "SIREN 123 456 789 – RCS Lyon"
        private static string FormatRegistration(string siren, string tradeRegisterCity)
        {
            var registration = $"SIREN {siren[..3]}\u00A0{siren[3..6]}\u00A0{siren[6..]}";
            return string.IsNullOrWhiteSpace(tradeRegisterCity) ? registration : $"{registration} – RCS {tradeRegisterCity}";
        }

        private static string FormatDate(DateOnly date) => date.ToString("dd/MM/yyyy", French);

        // fr-FR uses a narrow no-break space as thousands separator: use a regular no-break space the font renders
        private static string FormatCurrency(decimal amount) => amount.ToString("C", French).Replace('\u202F', '\u00A0');
    }
}
