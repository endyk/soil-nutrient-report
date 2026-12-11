import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = {
  title: "Soil Nutrient Report",
  description: "Estimate the value of residual nitrogen, phosphorus and potassium from one field's soil test.",
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html lang="en">
      <body>{children}</body>
    </html>
  );
}
