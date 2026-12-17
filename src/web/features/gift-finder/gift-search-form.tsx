"use client";

import { useRef, useState, type FormEvent } from "react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { cn } from "@/lib/utils";

const examples = [
  {
    label: "Für jemanden, der nichts will",
    prompt: "Mein Vater hat Geburtstag. Er liebt Kaffee, kocht gerne und sagt, er habe schon alles. Bitte keine Socken. Die hat er seit 1998.",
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
  { label: "Offen", value: "" },
];

function PresetButton({
  children,
  className,
  onClick,
  pressed,
}: {
  children: string;
  className: string;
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

export function GiftSearchForm() {
  const [prompt, setPrompt] = useState(examples[0].prompt);
  const [budget, setBudget] = useState("80.00");
  const [invalidField, setInvalidField] = useState<"prompt" | "budget" | null>(null);
  const [submitted, setSubmitted] = useState(false);
  const promptRef = useRef<HTMLTextAreaElement>(null);
  const budgetRef = useRef<HTMLInputElement>(null);

  function updatePrompt(value: string) {
    setPrompt(value);
    setSubmitted(false);
    setInvalidField((field) => field === "prompt" ? null : field);
  }

  function updateBudget(value: string) {
    setBudget(value);
    setSubmitted(false);
    setInvalidField((field) => field === "budget" ? null : field);
  }

  function submitSearch(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (!prompt.trim()) {
      setInvalidField("prompt");
      promptRef.current?.focus();
      return;
    }

    if (budget.trim() && !/^\d+(?:[.,]\d{1,2})?$/.test(budget.trim())) {
      setInvalidField("budget");
      budgetRef.current?.focus();
      return;
    }

    setInvalidField(null);
    setSubmitted(true);
  }

  return (
    <form
      aria-labelledby="finder-heading"
      onSubmit={submitSearch}
      className="flex min-w-0 flex-col gap-4 lg:col-start-2 lg:row-span-2 lg:row-start-1 lg:pr-3 lg:pl-6"
    >
      <h2 id="finder-heading" className="font-heading text-[34px]/9 font-bold">
        <label htmlFor="gift-prompt">Was suchst du?</label>
      </h2>
      <p id="finder-hinweise" className="text-base/[21px] text-muted-foreground">
        Beschreib die Person, den Anlass und was auf keinen Fall in Frage kommt.
      </p>

      <div className="flex min-h-[200px] flex-col gap-3 rounded-lg border border-input bg-white p-[18px] focus-within:border-ring focus-within:ring-1 focus-within:ring-ring">
        <Textarea
          id="gift-prompt"
          ref={promptRef}
          value={prompt}
          onChange={(event) => updatePrompt(event.target.value)}
          aria-required="true"
          aria-invalid={invalidField === "prompt" || undefined}
          aria-describedby={invalidField === "prompt" ? "prompt-hint prompt-error" : "prompt-hint"}
          className="min-h-[26px] max-h-[340px] resize-none rounded-none border-0 p-0 text-[20px]/[26px] focus-visible:ring-0"
        />
        <p id="prompt-hint" className="text-[13px]/[17px] text-muted-foreground">
          Ein paar ehrliche Hinweise genügen.
        </p>
        {invalidField === "prompt" && (
          <p id="prompt-error" role="alert" className="text-sm text-destructive">
            Beschreib kurz, für wen du ein Geschenk suchst.
          </p>
        )}
      </div>

      <p id="example-heading" className="text-[13px]/[17px] font-medium text-muted-foreground">
        Keine Idee, wie anfangen?
      </p>
      <div role="group" aria-labelledby="example-heading" className="flex min-h-[38px] flex-wrap items-center gap-2">
        {examples.map((example) => (
          <PresetButton
            key={example.label}
            className={example.width}
            onClick={() => {
              updatePrompt(example.prompt);
              if (example.budget) updateBudget(example.budget);
              promptRef.current?.focus();
            }}
          >
            {example.label}
          </PresetButton>
        ))}
      </div>

      <hr className="border-border" />

      <div className="flex min-h-[55px] flex-wrap items-center justify-between gap-x-4 gap-y-2">
        <label htmlFor="gift-budget" className="text-[17px]/[22px] font-bold">
          Maximales Budget
        </label>
        <div className="flex h-[50px] w-40 items-center gap-[22px] rounded-lg border border-input bg-white px-[14px] focus-within:border-ring focus-within:ring-1 focus-within:ring-ring">
          <span id="budget-currency" className="text-base/[21px]">CHF</span>
          <Input
            id="gift-budget"
            ref={budgetRef}
            type="text"
            inputMode="decimal"
            autoComplete="off"
            value={budget}
            onChange={(event) => updateBudget(event.target.value)}
            aria-describedby={invalidField === "budget" ? "budget-currency budget-error" : "budget-currency"}
            aria-invalid={invalidField === "budget" || undefined}
            className="h-full min-w-0 rounded-none border-0 p-0 text-base/[21px] shadow-none focus-visible:ring-0 md:text-base/[21px]"
          />
        </div>
        {invalidField === "budget" && (
          <p id="budget-error" role="alert" className="w-full text-sm text-destructive">
            Gib einen CHF-Betrag mit höchstens zwei Nachkommastellen ein.
          </p>
        )}
      </div>

      <div role="group" aria-label="Budgetvorschläge" className="flex min-h-10 flex-wrap items-center gap-2">
        {budgets.map(({ label, value }) => (
          <PresetButton
            key={label}
            className={value ? "sm:w-[100px]" : "sm:w-[94px]"}
            pressed={value === budget}
            onClick={() => updateBudget(value)}
          >
            {label}
          </PresetButton>
        ))}
      </div>

      <Button type="submit" className="mt-[26px] h-[54px] w-full gap-3 border-0 text-[15px]/5">
        Geschenke finden <span aria-hidden="true">→</span>
      </Button>
      <p className="text-[13px]/[17px] text-muted-foreground">
        Die KI hat Ideen. Ob sie gut sind, entscheidest du.
      </p>
      <div role="status" className={submitted ? "text-sm text-accent" : "sr-only"}>
        {submitted ? "Demo-Suche bereit. Die Empfehlungen folgen in einer späteren Vorschau." : null}
      </div>
    </form>
  );
}
