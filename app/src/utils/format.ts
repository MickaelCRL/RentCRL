const currencyFormatter = new Intl.NumberFormat("fr-FR", {
  style: "currency",
  currency: "EUR",
});

const dateFormatter = new Intl.DateTimeFormat("fr-FR", {
  day: "2-digit",
  month: "short",
  year: "numeric",
});

export function formatCurrency(value?: number | null) {
  return value === undefined || value === null
    ? "—"
    : currencyFormatter.format(value);
}

export function formatDate(value?: string | null) {
  return value ? dateFormatter.format(new Date(value)) : "—";
}
