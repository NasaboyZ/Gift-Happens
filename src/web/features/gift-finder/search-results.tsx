import Image from "next/image";
import type { Ref } from "react";

import { Button } from "@/components/ui/button";
import type { RecommendationItem, RecommendationRequest, RecommendationResponse } from "@/lib/api";

import { formatChf } from "./budget";

export type SearchState =
  | { status: "idle" | "loading" | "cancelled" }
  | { status: "error"; message: string }
  | { status: "complete"; input: RecommendationRequest; result: RecommendationResponse };

const gridClass = "grid grid-cols-1 gap-x-[18px] gap-y-8 sm:grid-cols-2 xl:grid-cols-3";
const imageClass = "relative aspect-[319/268] max-h-[268px] rounded-sm";
const demoImages = new Map([
  ["demo:espresso-01", "/gift-results/espressokocher.png"],
  ["demo:coffee-grinder-01", "/gift-results/handkaffeemuehle.png"],
]);
const availability = {
  available: "Verfügbar",
  unavailable: "Nicht verfügbar",
  unknown: "Verfügbarkeit unbekannt",
};

function RecommendationCard({ item, showHeadline }: { item: RecommendationItem; showHeadline: boolean }) {
  const { product } = item;
  const suppliedImage = product.imageUrl;
  const image = suppliedImage?.startsWith("https://") ||
    (suppliedImage?.startsWith("/") && !suppliedImage.startsWith("//") && !suppliedImage.includes("\\"))
    ? suppliedImage
    : product.isDemo ? demoImages.get(product.id) : undefined;
  const price = product.currency === "CHF" && product.priceRappen !== null
    ? formatChf(product.priceRappen)
    : "Preis unbekannt";

  return (
    <li className="flex min-w-0 flex-col gap-[9px] wrap-anywhere">
      {image ? (
        <div className={imageClass}>
          <Image
            src={image}
            alt={product.title}
            fill
            unoptimized
            sizes="(min-width: 640px) 320px, calc(100vw - 40px)"
            className="rounded-sm object-contain"
          />
        </div>
      ) : (
        <div className={`${imageClass} grid place-items-center bg-muted/45 text-sm text-muted-foreground max-sm:aspect-auto max-sm:min-h-20`}>
          Kein Produktbild
        </div>
      )}
      {showHeadline && item.headline && (
        <p className="font-heading text-xl/[21px] font-bold">{item.headline}</p>
      )}
      <div className="flex flex-wrap items-baseline justify-between gap-x-3 gap-y-1">
        <h2 className="text-[15px]/5 font-medium">{product.title}</h2>
        <p className="text-[17px]/[22px] font-bold">{price}</p>
      </div>
      <p className="text-sm/[18px] text-muted-foreground">{item.reason}</p>
      {item.outcome === "reject" && <p className="text-sm font-semibold">Kein Kauf empfohlen</p>}
      {item.caution && <p className="border-l-2 border-accent pl-2 text-sm">{item.caution}</p>}
      <details className="mt-auto">
        <Button variant="outline" asChild className="h-11 w-full cursor-pointer list-none bg-white [&::-webkit-details-marker]:hidden">
          <summary>Details ansehen<span className="sr-only"> zu {product.title}</span></summary>
        </Button>
        <div className="space-y-1.5 pt-2 text-sm text-muted-foreground">
          <p>{product.description}</p>
          <p>{availability[product.availability]}{product.isDemo && " im Demo-Katalog"}</p>
          {product.priceObservedAt && (
            <p>
              Preisstand{" "}
              <time dateTime={product.priceObservedAt}>
                {new Intl.DateTimeFormat("de-CH", { timeZone: "Europe/Zurich" })
                  .format(new Date(product.priceObservedAt))}
              </time>
            </p>
          )}
        </div>
      </details>
    </li>
  );
}

function ResultContent({ result, edited }: { result: RecommendationResponse; edited: boolean }) {
  const { items, intent } = result;
  const headline = items[0]?.headline;
  const sharedHeadline = headline && items.every((item) => item.headline === headline) ? headline : null;

  return (
    <>
      <p className="text-[15px]/5 text-muted-foreground">
        {intent.maxBudgetRappen !== null
          ? `Maximal ${formatChf(intent.maxBudgetRappen)} pro Idee`
          : "Budget offen"}
        {result.isDemo && " · Demo-Katalog"}
      </p>
      {intent.suggestedBudgetRappen !== null && (
        <p className="text-sm text-muted-foreground">
          In deiner Beschreibung steht ein Budget von {formatChf(intent.suggestedBudgetRappen)}.
          Wenn es verbindlich sein soll, trag es als maximales Budget ein und such erneut.
        </p>
      )}
      {edited && (
        <p className="text-sm text-muted-foreground">Die Treffer gehören zur vorherigen Suche.</p>
      )}
      {result.status === "degraded" && (
        <p className="rounded-lg border border-border bg-muted/45 p-4 text-sm">
          Die automatische Auswertung war eingeschränkt. Diese Vorschläge kommen aus der einfachen Katalogsuche.
        </p>
      )}
      {(result.status === "clarify" || result.status === "noMatch") ? (
        <div className="space-y-2 rounded-lg border border-border bg-white p-5">
          <p>{result.question ?? result.reason ?? "Zu diesen Angaben haben wir noch keine passende Idee."}</p>
          <p className="text-sm text-muted-foreground">
            Du kannst deine Beschreibung oder das Budget ändern und erneut suchen.
          </p>
        </div>
      ) : (
        <>
          {sharedHeadline && <p className="text-[17px]/[22px] text-muted-foreground">{sharedHeadline}</p>}
          <ul aria-label="Geschenkideen" className={gridClass}>
            {items.map((item) => (
              <RecommendationCard key={item.product.id} item={item} showHeadline={!sharedHeadline} />
            ))}
          </ul>
        </>
      )}
    </>
  );
}

export function SearchResults({
  search,
  headingRef,
  onCancel,
  edited,
}: {
  search: SearchState;
  headingRef: Ref<HTMLHeadingElement>;
  onCancel: () => void;
  edited: boolean;
}) {
  const result = search.status === "complete" ? search.result : null;
  const count = result?.items.length ?? 0;
  const title = search.status === "loading" ? "Geschenkideen werden gesucht"
    : search.status === "error" ? "Die Suche wurde unterbrochen"
    : search.status === "cancelled" ? "Suche abgebrochen"
    : result?.status === "noMatch" ? "Keine passende Idee"
    : result?.status === "clarify" ? "Eine Frage ist noch offen"
    : "Geschenkideen für deine Suche";

  return (
    <section aria-labelledby="results-heading" className="flex min-w-0 flex-col gap-3.5">
      <div className="flex min-h-[51px] flex-wrap items-center justify-between gap-x-4 gap-y-2">
        <h1
          id="results-heading"
          ref={headingRef}
          tabIndex={-1}
          className="font-heading text-[clamp(28px,4vw,38px)]/[1.08] font-bold focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-ring"
        >
          {title}
        </h1>
        {count > 0 && <p className="text-sm text-muted-foreground">{count === 1 ? "1 Idee" : `${count} Ideen`}</p>}
      </div>
      <p role="status" className="sr-only">
        {count ? `${count === 1 ? "1 Idee" : `${count} Ideen`} gefunden` : title}
        {result?.status === "degraded" && ". Automatische Auswertung eingeschränkt."}
      </p>
      {search.status === "loading" && (
        <>
          <Button variant="outline" type="button" onClick={onCancel} className="h-11 self-start bg-white">
            Suche abbrechen
          </Button>
          <div aria-hidden="true" className={gridClass}>
            {[1, 2, 3].map((item) => (
              <div key={item} className="space-y-3 motion-safe:animate-pulse">
                <div className={`${imageClass} bg-muted`} />
                <div className="h-5 w-2/3 rounded-sm bg-muted" />
                <div className="h-4 w-5/6 rounded-sm bg-muted" />
              </div>
            ))}
          </div>
        </>
      )}
      {search.status === "error" && (
        <p role="alert" className="rounded-lg border border-border bg-white p-5">{search.message}</p>
      )}
      {search.status === "cancelled" && (
        <p className="text-muted-foreground">Deine Angaben sind noch da. Du kannst jederzeit erneut suchen.</p>
      )}
      {result && <ResultContent result={result} edited={edited} />}
    </section>
  );
}
