const usd = new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" });
const pounds = new Intl.NumberFormat("en-US", { maximumFractionDigits: 2 });

export function formatUsd(value: number): string {
  return usd.format(value);
}

export function formatPounds(value: number): string {
  return pounds.format(value);
}
