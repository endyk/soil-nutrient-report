const usd = new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" });
const usdPrice = new Intl.NumberFormat("en-US", { style: "currency", currency: "USD", minimumFractionDigits: 2, maximumFractionDigits: 4 });
const pounds = new Intl.NumberFormat("en-US", { maximumFractionDigits: 2 });

export function formatUsd(value: number): string {
  return usd.format(value);
}

/** Per-pound prices keep up to four decimals (for example $0.6000 prints as $0.60, $0.0625 stays exact). */
export function formatPrice(value: number): string {
  return usdPrice.format(value);
}

export function formatPounds(value: number): string {
  return pounds.format(value);
}

/** Signed pounds for the hindcast adjustment column. */
export function formatSignedPounds(value: number): string {
  return value > 0 ? `+${pounds.format(value)}` : pounds.format(value);
}
