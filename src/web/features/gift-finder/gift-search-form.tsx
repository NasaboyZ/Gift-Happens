"use client";

import { useEffect, useRef, useState, type FormEvent, type ReactNode } from "react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { recommendationErrorMessage, requestRecommendations } from "@/lib/api";
import { cn } from "@/lib/utils";

import { parseBudgetRappen, queryLimit } from "./budget";
import { SearchResults, type SearchState } from "./search-results";

const examples = [
  {
    label: "Für jemanden, der nichts will",
    prompt: "Mein Vater hat Geburtstag und liebt Kaffee und Kochen. Bitte keine Socken.",
    width: "xl:w-[223px]",
  },
  {
    label: "Wichteln unter 30",
    prompt: "Ich suche ein Wichtelgeschenk für jemanden, den ich kaum kenne. Es soll unter CHF 30 kosten.",
    budget: "29.99",
    width: "xl:w-40",
  },
  {
    label: "Gestern vergessen",
    prompt: "Der Geburtstag war gestern. Ich brauche ein Geschenk, das ich heute noch besorgen kann.",
    width: "xl:w-[173px]",
  },
];

const budgets = [
  { label: "CHF 25", value: "25.00" },
  { label: "CHF 50", value: "50.00" },
  { label: "CHF 100", value: "100.00" },
];

function PresetButton({
  children,
  className,
  onClick,
  pressed,
}: {
  children: string;
  className?: string;
  onClick: () => void;
  pressed?: boolean;
}) {
  return (
    <Button
      type="button"
      variant="outline"
      aria-pressed={pressed}
      className={cn(
        "h-auto min-h-9 justify-start rounded-[3px] px-2.5 py-2 text-left text-[13px]/[17px] whitespace-normal aria-pressed:border-accent aria-pressed:text-accent",
        className,
      )}
      onClick={onClick}
    >
      {children}
    </Button>
  );
}

export function GiftFinder({ intro, illustration }: { intro: ReactNode; illustration: ReactNode }) {
  const [prompt, setPrompt] = useState(examples[0].prompt);
  const [budget, setBudget] = useState("");
  const [openBudget, setOpenBudget] = useState(false);
  const [invalidField, setInvalidField] = useState<"prompt" | "budget" | null>(null);
  const [search, setSearch] = useState<SearchState>({ status: "idle" });
  const promptRef = useRef<HTMLTextAreaElement>(null);
  const budgetRef = useRef<HTMLInputElement>(null);
  const resultsHeading = useRef<HTMLHeadingElement>(null);
  const activeRequest = useRef<AbortController | null>(null);
  const compact = search.status !== "idle";
  const loading = search.status === "loading";

  useEffect(() => () => {
    activeRequest.current?.abort();
    activeRequest.current = null;
  }, []);

  useEffect(() => {
    if (compact) resultsHeading.current?.focus();
  }, [compact]);

  function updateBudget(value: string) {
    setBudget(value);
    setOpenBudget(false);
    setInvalidField((field) => field === "budget" ? null : field);
  }

  function cancelSearch() {
    activeRequest.current?.abort();
    activeRequest.current = null;
    setSearch({ status: "cancelled" });
    promptRef.current?.focus();
  }

  async function submitSearch(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (activeRequest.current) return;

    const query = prompt.trim();
    if (!query || prompt.length > queryLimit) {
      setInvalidField("prompt");
      promptRef.current?.focus();
      return;
    }

    const maxBudgetRappen = openBudget ? null : parseBudgetRappen(budget);
    if (maxBudgetRappen === undefined) {
      setInvalidField("budget");
      budgetRef.current?.focus();
      return;
    }

    const request = new AbortController();
    const input = { query, maxBudgetRappen };
    activeRequest.current = request;
    setInvalidField(null);
    setSearch({ status: "loading" });
    resultsHeading.current?.focus();

    try {
      const result = await requestRecommendations(input, request.signal);
      if (activeRequest.current === request) setSearch({ status: "complete", input, result });
    } catch (error) {
      if (activeRequest.current === request) {
        setSearch({ status: "error", message: recommendationErrorMessage(error) });
      }
    } finally {
      if (activeRequest.current === request) activeRequest.current = null;
    }
  }

  const edited = search.status === "complete" &&
    (search.input.query !== prompt.trim() ||
      search.input.maxBudgetRappen !== (openBudget ? null : parseBudgetRappen(budget)));

  return (
    <main
      className={cn(
        "mx-auto grid w-full max-w-[1440px] content-start gap-y-8 px-5 pt-8 pb-[25px] sm:px-8 lg:min-h-[783px] lg:px-10",
        compact
          ? "lg:grid-cols-[minmax(240px,25.6%)_minmax(0,1fr)] lg:gap-x-4 lg:pt-[34px]"
          : "lg:grid-cols-[minmax(0,644fr)_minmax(0,672fr)] lg:grid-rows-[auto_1fr] lg:gap-x-[clamp(24px,3.05556vw,44px)] lg:gap-y-[15px] lg:pt-9",
      )}
    >
      {!compact && intro}
      <form
        aria-labelledby="finder-heading"
        onSubmit={submitSearch}
        className={cn(
          "flex min-w-0 flex-col gap-4",
          compact
            ? "border-b border-border pb-6 lg:border-r lg:border-b-0 lg:pr-4 lg:pb-0"
            : "lg:col-start-2 lg:row-span-2 lg:row-start-1 lg:pr-3 lg:pl-6",
        )}
      >
        <h2 id="finder-heading" className={cn("font-heading font-bold", compact ? "text-[23px]/6" : "text-[34px]/9")}>
          <label htmlFor="gift-prompt">{compact ? "Deine Suche" : "Was suchst du?"}</label>
        </h2>
        {!compact && (
          <p id="finder-hinweise" className="text-base/[21px] text-muted-foreground">
            Beschreib die Person, den Anlass und was auf keinen Fall in Frage kommt.
          </p>
        )}

        <div className={cn(
          "flex flex-col gap-3 rounded-lg border border-input bg-white focus-within:border-ring focus-within:ring-1 focus-within:ring-ring",
          compact ? "min-h-44 p-[14px]" : "min-h-[200px] p-[18px]",
        )}>
          <Textarea
            id="gift-prompt"
            ref={promptRef}
            value={prompt}
            readOnly={loading}
            onChange={(event) => {
              setPrompt(event.target.value);
              setInvalidField((field) => field === "prompt" ? null : field);
            }}
            aria-required="true"
            aria-invalid={invalidField === "prompt" || undefined}
            aria-describedby={invalidField === "prompt" ? "prompt-hint prompt-error" : "prompt-hint"}
            className={cn(
              "max-h-[340px] flex-1 resize-none rounded-none border-0 p-0 focus-visible:ring-0",
              compact ? "min-h-36 text-[17px]/[22px]" : "min-h-[26px] text-[20px]/[26px]",
            )}
          />
          <p id="prompt-hint" className={cn("text-[13px]/[17px] text-muted-foreground", compact && "sr-only")}>
            Ein paar ehrliche Hinweise genügen. Maximal 1200 Zeichen.
          </p>
          {invalidField === "prompt" && (
            <p id="prompt-error" role="alert" className="text-sm text-destructive">
              {prompt.length > queryLimit
                ? "Kürze deine Beschreibung auf maximal 1200 Zeichen."
                : "Beschreib kurz, für wen du ein Geschenk suchst."}
            </p>
          )}
        </div>

        {!compact && (
          <>
            <p id="example-heading" className="text-[13px]/[17px] font-medium text-muted-foreground">
              Keine Idee, wie anfangen?
            </p>
            <div role="group" aria-labelledby="example-heading" className="flex min-h-[38px] flex-wrap items-center gap-2">
              {examples.map((example) => (
                <PresetButton
                  key={example.label}
                  className={example.width}
                  onClick={() => {
                    setPrompt(example.prompt);
                    setInvalidField(null);
                    if (example.budget) updateBudget(example.budget);
                    promptRef.current?.focus();
                  }}
                >
                  {example.label}
                </PresetButton>
              ))}
            </div>

            <hr className="border-border" />
          </>
        )}

        <div className={cn(
          "flex flex-wrap justify-between gap-x-4 gap-y-2",
          compact ? "flex-col" : "min-h-[55px] items-center",
        )}>
          <label htmlFor="gift-budget" className={cn("font-bold", compact ? "text-[15px]/5" : "text-[17px]/[22px]")}>
            Maximales Budget
          </label>
          <div className={cn(
            "flex items-center gap-3 rounded-lg border border-input bg-white px-[14px] focus-within:border-ring focus-within:ring-1 focus-within:ring-ring",
            compact ? "h-12 w-full" : "h-[50px] w-40",
          )}>
            <span id="budget-currency" className="text-base/[21px]">CHF</span>
            <Input
              id="gift-budget"
              ref={budgetRef}
              type="text"
              inputMode="decimal"
              autoComplete="off"
              value={budget}
              readOnly={loading}
              placeholder={openBudget ? "Offen" : "z. B. 80.00"}
              onChange={(event) => updateBudget(event.target.value)}
              aria-describedby={invalidField === "budget" ? "budget-currency budget-error" : "budget-currency"}
              aria-invalid={invalidField === "budget" || undefined}
              className="h-full min-w-0 rounded-none border-0 p-0 text-base/[21px] shadow-none focus-visible:ring-0 md:text-base/[21px]"
            />
          </div>
          {invalidField === "budget" && (
            <p id="budget-error" role="alert" className="w-full text-sm text-destructive">
              Gib CHF 0.01 bis CHF 1’000.00 mit maximal zwei Nachkommastellen ein oder wähle «Offen».
            </p>
          )}
        </div>

        <fieldset
          aria-label="Budgetvorschläge"
          disabled={loading}
          className="flex min-h-10 flex-wrap items-center gap-2"
        >
          {budgets.map(({ label, value }) => (
            <PresetButton
              key={label}
              className={compact ? undefined : "sm:w-[100px]"}
              pressed={value === budget}
              onClick={() => updateBudget(value)}
            >
              {label}
            </PresetButton>
          ))}
          <PresetButton
            className={compact ? undefined : "sm:w-[94px]"}
            pressed={openBudget}
            onClick={() => {
              updateBudget("");
              setOpenBudget(true);
            }}
          >
            Offen
          </PresetButton>
        </fieldset>

        <Button
          type="submit"
          variant={compact ? "outline" : "default"}
          disabled={loading}
          className={cn(
            "w-full gap-3 text-[15px]/5",
            compact ? "h-11 bg-white" : "mt-[26px] h-[54px] border-0",
          )}
        >
          {compact ? "Suche anpassen" : "Geschenk finden"}
          {!compact && <span aria-hidden="true">→</span>}
        </Button>
        {compact ? (
          <p id="finder-hinweise" className="text-sm text-muted-foreground">
            Ändere die Beschreibung oder das Budget, wenn du andere Ideen sehen möchtest.
          </p>
        ) : (
          <p className="text-[13px]/[17px] text-muted-foreground">
            Für die Suche reichen Interessen und Anlass. Lass Namen und andere persönliche Angaben weg.
          </p>
        )}
      </form>
      {compact
        ? <SearchResults search={search} headingRef={resultsHeading} onCancel={cancelSearch} edited={edited} />
        : illustration}
    </main>
  );
}
