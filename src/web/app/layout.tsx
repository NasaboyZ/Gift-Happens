import type { Metadata } from "next";
import localFont from "next/font/local";
import type { ReactNode } from "react";
import "./globals.css";

const bodyFont = localFont({
  src: "./fonts/dmsans.ttf",
  variable: "--font-dm-sans",
  weight: "100 1000",
  display: "swap",
});

const headingFont = localFont({
  src: "./fonts/spacegrotesk.ttf",
  variable: "--font-space-grotesk",
  weight: "300 700",
  display: "swap",
});

export const metadata: Metadata = {
  title: "Gift Happens",
  description: "Der unabhängige Geschenkberater für die Schweiz.",
};

export default function RootLayout({ children }: { children: ReactNode }) {
  return (
    <html lang="de-CH" className={`${bodyFont.variable} ${headingFont.variable}`}>
      <body>{children}</body>
    </html>
  );
}
