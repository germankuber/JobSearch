import { useState, useMemo, useEffect } from "react";
import { Loader2, Search, X } from "lucide-react";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogDescription,
  DialogFooter,
  Button,
} from "@/shared/ui";

interface KeywordSelectorPopupProps {
  open: boolean;
  onClose: () => void;
  questionText: string;
  onSearch: (keywords: string[]) => void;
  searching?: boolean;
}

// Common stop words to filter out by default
const STOP_WORDS = new Set([
  "what", "is", "your", "the", "a", "an", "do", "does", "are", "can", "could", "would", "will",
  "how", "why", "when", "where", "which", "who", "whom", "whose", "have", "has", "had",
  "be", "been", "being", "am", "was", "were", "this", "that", "these", "those",
  "i", "you", "he", "she", "it", "we", "they", "me", "him", "her", "us", "them",
  "my", "our", "his", "its", "their", "mine", "ours", "yours", "hers", "theirs",
  "of", "in", "to", "for", "with", "on", "at", "by", "from", "as", "into", "about",
  "if", "or", "and", "but", "not", "no", "yes", "so", "than", "then", "too", "very",
  "just", "only", "also", "any", "all", "each", "every", "both", "few", "more", "most",
  "other", "some", "such", "own", "same", "please", "provide", "enter", "select", "choose",
]);

export function KeywordSelectorPopup({
  open,
  onClose,
  questionText,
  onSearch,
  searching = false,
}: KeywordSelectorPopupProps) {
  // Extract words from question
  const words = useMemo(() => {
    return questionText
      .toLowerCase()
      .split(/[\s?!.,;:()\[\]\/\-_"']+/)
      .filter((w) => w.length > 2)
      .filter((w, i, arr) => arr.indexOf(w) === i); // unique
  }, [questionText]);

  // Pre-select non-stop words
  const [selectedWords, setSelectedWords] = useState<Set<string>>(new Set());

  // Reset selection when question changes
  useEffect(() => {
    setSelectedWords(new Set(words.filter((w) => !STOP_WORDS.has(w))));
  }, [words]);

  const toggleWord = (word: string) => {
    setSelectedWords((prev) => {
      const next = new Set(prev);
      if (next.has(word)) {
        next.delete(word);
      } else {
        next.add(word);
      }
      return next;
    });
  };

  const handleSearch = () => {
    const keywords = Array.from(selectedWords);
    if (keywords.length > 0) {
      onSearch(keywords);
    }
  };

  const selectAll = () => {
    setSelectedWords(new Set(words));
  };

  const selectNone = () => {
    setSelectedWords(new Set());
  };

  return (
    <Dialog open={open} onOpenChange={onClose}>
      <DialogContent className="max-w-2xl">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <Search className="h-5 w-5 text-primary" />
            Seleccionar palabras clave
          </DialogTitle>
          <DialogDescription>
            Haz click en las palabras que quieres usar para buscar preguntas similares
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4">
          {/* Original question */}
          <div className="rounded-lg bg-muted/50 p-3">
            <p className="text-sm text-muted-foreground mb-1">Pregunta original:</p>
            <p className="text-foreground">{questionText}</p>
          </div>

          {/* Selection controls */}
          <div className="flex items-center justify-between">
            <span className="text-sm text-muted-foreground">
              {selectedWords.size} de {words.length} palabras seleccionadas
            </span>
            <div className="flex gap-2">
              <Button variant="ghost" size="sm" onClick={selectAll}>
                Todas
              </Button>
              <Button variant="ghost" size="sm" onClick={selectNone}>
                Ninguna
              </Button>
            </div>
          </div>

          {/* Word chips */}
          <div className="flex flex-wrap gap-1.5 p-4 rounded-lg border bg-card min-h-[100px]">
            {words.map((word) => {
              const isSelected = selectedWords.has(word);
              const isStopWord = STOP_WORDS.has(word);
              return (
                <button
                  key={word}
                  onClick={() => toggleWord(word)}
                  className={`
                    inline-flex items-center justify-center
                    px-2 py-px rounded text-xs font-medium leading-tight
                    border transition-all duration-150 cursor-pointer
                    ${isSelected
                      ? "bg-primary text-primary-foreground border-primary shadow-sm"
                      : isStopWord
                        ? "bg-muted/30 text-muted-foreground border-transparent hover:bg-muted/50 hover:border-muted"
                        : "bg-card text-foreground border-border hover:bg-accent hover:border-accent-foreground/20"
                    }
                  `}
                >
                  {word}
                </button>
              );
            })}
          </div>

          {selectedWords.size > 0 && (
            <div className="rounded-lg bg-primary/10 border border-primary/20 p-3">
              <p className="text-sm text-muted-foreground mb-1">Keywords seleccionadas:</p>
              <p className="font-mono text-primary">
                {Array.from(selectedWords).join(" ")}
              </p>
            </div>
          )}
        </div>

        <DialogFooter className="gap-2">
          <Button variant="outline" onClick={onClose}>
            <X className="h-4 w-4 mr-2" />
            Omitir búsqueda
          </Button>
          <Button
            onClick={handleSearch}
            disabled={searching || selectedWords.size === 0}
          >
            {searching ? (
              <Loader2 className="h-4 w-4 animate-spin mr-2" />
            ) : (
              <Search className="h-4 w-4 mr-2" />
            )}
            Buscar similares
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
