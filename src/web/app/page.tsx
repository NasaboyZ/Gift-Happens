import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";

export default function Home() {
  return (
    <main className="mx-auto grid min-h-dvh max-w-6xl content-start px-6 pt-12 pb-20 sm:px-12 sm:pt-24 lg:grid-cols-[3fr_2fr] lg:gap-x-16 lg:pt-32">
      <div className="border-t border-border pt-6 lg:pt-8">
        <h1 className="text-[clamp(3.25rem,9vw,7.5rem)] leading-none font-bold tracking-[-0.075em]">
          Gift Happens
        </h1>
        <p className="mt-6 max-w-[28ch] text-xl leading-snug sm:text-2xl">
          Geschenkideen für die Schweiz. Auch wenn du ausser «hat schon alles»
          kaum Anhaltspunkte hast.
        </p>
      </div>

      <div className="mt-12 border-t-4 border-ring pt-5 lg:mt-0 lg:pt-7">
        <label htmlFor="gift-brief" className="text-lg font-semibold">
          Was für ein Geschenk suchst du?
        </label>
        <Input
          id="gift-brief"
          autoComplete="off"
          aria-describedby="search-status"
          className="mt-3 h-12 px-3 md:text-base"
          placeholder="Zum Beispiel für meinen Götti, bis CHF 60"
        />
        <Button type="button" size="lg" disabled className="mt-3 h-11 px-4">
          Geschenkideen finden
        </Button>
        <p id="search-status" className="mt-3 text-sm text-muted-foreground">
          Die Suche ist in dieser Vorschau noch deaktiviert.
        </p>
      </div>
    </main>
  );
}
