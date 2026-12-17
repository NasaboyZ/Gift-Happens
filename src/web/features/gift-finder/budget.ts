export const queryLimit = 1200;

export function parseBudgetRappen(value: string): number | undefined {
  const match = /^(\d+)(?:[.,](\d{1,2}))?$/.exec(value.trim());
  if (!match) return undefined;

  const francs = Number(match[1]);
  const cents = Number((match[2] ?? "").padEnd(2, "0"));
  const rappen = francs * 100 + cents;
  return rappen >= 1 && rappen <= 100_000 ? rappen : undefined;
}

const chf = new Intl.NumberFormat("de-CH", { style: "currency", currency: "CHF" });

export function formatChf(rappen: number) {
  return chf.format(rappen / 100);
}
