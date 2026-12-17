import Image from "next/image";

import { SiteFooter, SiteHeader } from "@/components/site-chrome";
import { GiftSearchForm } from "@/features/gift-finder/gift-search-form";

export default function Home() {
  return (
    <div className="flex min-h-dvh flex-col">
      <SiteHeader />
      <main className="mx-auto grid w-full max-w-[1440px] content-start gap-y-8 px-5 pt-8 pb-[25px] sm:px-8 lg:min-h-[783px] lg:grid-cols-[minmax(0,644fr)_minmax(0,672fr)] lg:grid-rows-[auto_1fr] lg:gap-x-[clamp(24px,3.05556vw,44px)] lg:gap-y-[15px] lg:px-10 lg:pt-9">
        <div className="flex min-w-0 flex-col gap-[15px] lg:col-start-1 lg:row-start-1">
          <h1 className="flex flex-col gap-[15px] font-heading font-bold">
            <span className="text-[clamp(36px,5vw,72px)]/[1.05556]">Er braucht nichts.</span>
            <span className="text-[clamp(34px,4.58334vw,66px)]/[1.06061] text-accent">
              Du offenbar schon.
            </span>
          </h1>
          <p className="text-[23px]/[30px] font-medium">Nämlich eine Geschenkidee.</p>
        </div>

        <GiftSearchForm />

        <figure className="flex min-w-0 flex-col gap-[15px] lg:col-start-1 lg:row-start-2">
          <div className="relative mx-auto aspect-square w-full max-w-[390px] lg:mx-0 lg:aspect-[61/39] lg:max-w-[610px]">
            <Image
              src="/gift-finder/geschenkproblem.png"
              alt="Ein ratloser Mann blickt auf einen Stapel eingepackter Geschenke."
              fill
              sizes="(min-width: 1024px) 610px, (min-width: 430px) 390px, calc(100vw - 40px)"
              unoptimized
              className="rounded-[2px] object-contain"
            />
          </div>
          <figcaption className="text-[15px]/5 text-muted-foreground">
            Für Geburtstage, Weihnachten und andere Situationen,
            <br className="hidden xl:block" />
            {" "}in denen «Alles Gute» allein etwas mager ist.
          </figcaption>
        </figure>
      </main>
      <SiteFooter />
    </div>
  );
}
