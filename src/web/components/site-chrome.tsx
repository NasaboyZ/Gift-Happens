import Image from "next/image";
import Link from "next/link";

import { Button } from "@/components/ui/button";

export function SiteHeader() {
  return (
    <header className="border-b border-border">
      <div className="mx-auto grid max-w-[1440px] grid-cols-[1fr_auto] items-center gap-x-3 gap-y-2 px-5 py-3 sm:px-8 md:flex md:h-[74px] md:justify-between md:gap-6 md:py-0 lg:px-10">
        <Link href="/" className="font-heading text-[25px]/[33px] font-bold sm:text-[31px]/[33px]">
          gift happens.
        </Link>
        <nav aria-label="Hauptnavigation" className="order-last col-span-2 flex min-h-9 flex-wrap items-center gap-x-6 text-[15px]/5 md:order-none md:min-h-[42px] lg:w-[320px]">
          <Link href="/" aria-current="page" className="font-bold">
            Geschenkefinder
          </Link>
          <a href="#finder-hinweise" className="text-muted-foreground hover:underline">
            So funktioniert’s
          </a>
        </nav>
        <Button
          type="button"
          variant="ghost"
          disabled
          className="h-12 justify-start gap-2.5 px-0 text-base/[21px] font-bold disabled:opacity-100 lg:w-[148px]"
        >
          <Image src="/gift-finder/wish-bag.png" alt="" width={22} height={22} unoptimized />
          Wish Bag (0)
        </Button>
      </div>
    </header>
  );
}

export function SiteFooter() {
  return (
    <footer className="mt-auto border-t border-border text-xs/4 text-muted-foreground">
      <div className="mx-auto flex min-h-[41px] max-w-[1440px] flex-wrap items-center justify-between gap-x-5 gap-y-2 px-5 py-2 sm:px-8 lg:px-10">
        <p>Unabhängiges Portfolio-Projekt · Produktdaten im Entwurf sind fiktiv.</p>
        <p className="whitespace-pre">{"Datenschutz    ·    Impressum"}</p>
      </div>
    </footer>
  );
}
