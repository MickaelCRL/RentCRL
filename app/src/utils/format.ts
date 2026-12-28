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

const periodFormatter = new Intl.DateTimeFormat("fr-FR", {
  month: "long",
  year: "numeric",
});

// "2026-03" → "mars 2026"
export function formatPeriod(period: string) {
  const [year, month] = period.split("-").map(Number);
  return periodFormatter.format(new Date(year, month - 1, 1));
}

// Current month as "yyyy-MM", shifted by `offset` months
export function getPeriod(offset = 0, from = new Date()) {
  const date = new Date(from.getFullYear(), from.getMonth() + offset, 1);
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}`;
}

export function shiftPeriod(period: string, offset: number) {
  const [year, month] = period.split("-").map(Number);
  return getPeriod(offset, new Date(year, month - 1, 1));
}

// Local date as "yyyy-MM-dd" for date inputs
export function toDateInputValue(date = new Date()) {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}-${String(date.getDate()).padStart(2, "0")}`;
}
