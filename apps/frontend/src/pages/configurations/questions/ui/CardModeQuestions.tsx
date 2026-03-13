import { useState, useEffect, useCallback } from "react";
import { motion, AnimatePresence } from "framer-motion";
import {
  ChevronLeft,
  ChevronRight,
  Check,
  SkipForward,
  Loader2,
  X,
  Keyboard,
  ExternalLink,
} from "lucide-react";
import { Button, RadioGroup, SimpleSelect } from "@/shared/ui";
import {
  apiClient,
  ConfigurationFormQuestionDto,
  FormQuestionScope,
  FormQuestionStatus,
  AnswerFormQuestionRequest,
} from "@/shared/api";
import { AnswerToolbar } from "./AnswerToolbar";

interface CardModeQuestionsProps {
  questions: ConfigurationFormQuestionDto[];
  configurationId: string;
  onComplete: () => void;
  onExit: () => void;
}

const scopeOptions = [
  {
    value: FormQuestionScope.Provider,
    label: "Global",
    description: "Aplica a todos los trabajos",
  },
  {
    value: FormQuestionScope.Configuration,
    label: "Esta config",
    description: "Solo esta busqueda",
  },
];

export function CardModeQuestions({
  questions,
  configurationId,
  onComplete,
  onExit,
}: CardModeQuestionsProps) {
  const [currentIndex, setCurrentIndex] = useState(0);
  const [answer, setAnswer] = useState("");
  const [scope, setScope] = useState<FormQuestionScope>(FormQuestionScope.Provider);
  const [saving, setSaving] = useState(false);
  const [direction, setDirection] = useState(0);
  const [answeredCount, setAnsweredCount] = useState(0);
  const [skippedCount, setSkippedCount] = useState(0);

  const currentQuestion = questions[currentIndex];
  const isLastQuestion = currentIndex === questions.length - 1;
  const progress = ((currentIndex + 1) / questions.length) * 100;

  // Initialize answer from current question - always default to Global (Provider) scope
  useEffect(() => {
    if (currentQuestion) {
      setAnswer(currentQuestion.answer || "");
      // Always default to Global scope for faster filling
      setScope(FormQuestionScope.Provider);
    }
  }, [currentQuestion]);

  const goToNext = useCallback(() => {
    if (isLastQuestion) {
      onComplete();
    } else {
      setDirection(1);
      setCurrentIndex((prev) => prev + 1);
    }
  }, [isLastQuestion, onComplete]);

  const goToPrevious = useCallback(() => {
    if (currentIndex > 0) {
      setDirection(-1);
      setCurrentIndex((prev) => prev - 1);
    }
  }, [currentIndex]);

  const saveAndNext = async () => {
    if (!currentQuestion?.id || !answer.trim()) return;

    setSaving(true);
    try {
      const request = new AnswerFormQuestionRequest({
        answer: answer.trim(),
        scope,
        providerId: scope === FormQuestionScope.Provider ? "11111111-1111-1111-1111-111111111111" : undefined,
        configurationId: scope === FormQuestionScope.Configuration ? configurationId : undefined,
      });

      await apiClient.answerFormQuestion(currentQuestion.id, request);
      setAnsweredCount((prev) => prev + 1);
      goToNext();
    } catch (err) {
      console.error("Error saving answer:", err);
    } finally {
      setSaving(false);
    }
  };

  const skipQuestion = () => {
    setSkippedCount((prev) => prev + 1);
    goToNext();
  };

  // Keyboard shortcuts
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Enter" && !e.shiftKey && answer.trim()) {
        e.preventDefault();
        saveAndNext();
      } else if (e.key === "Escape") {
        e.preventDefault();
        skipQuestion();
      } else if (e.key === "ArrowLeft") {
        e.preventDefault();
        goToPrevious();
      } else if (e.key === "ArrowRight" && !answer.trim()) {
        e.preventDefault();
        skipQuestion();
      }
    };

    window.addEventListener("keydown", handleKeyDown);
    return () => window.removeEventListener("keydown", handleKeyDown);
  }, [answer, goToPrevious, goToNext]);

  const cardVariants = {
    enter: (direction: number) => ({
      x: direction > 0 ? 300 : -300,
      opacity: 0,
      scale: 0.9,
    }),
    center: {
      x: 0,
      opacity: 1,
      scale: 1,
    },
    exit: (direction: number) => ({
      x: direction < 0 ? 300 : -300,
      opacity: 0,
      scale: 0.9,
    }),
  };

  const getFieldTypeLabel = (fieldType: string | undefined) => {
    switch (fieldType) {
      case "Text":
        return "Texto";
      case "TextArea":
        return "Texto largo";
      case "Select":
        return "Seleccion";
      case "Radio":
        return "Opcion unica";
      case "Checkbox":
        return "Opcion multiple";
      case "Autocomplete":
        return "Autocompletar";
      default:
        return fieldType;
    }
  };

  if (!currentQuestion) {
    return (
      <div className="flex items-center justify-center h-96">
        <Loader2 className="h-8 w-8 animate-spin" />
      </div>
    );
  }

  return (
    <div className="flex flex-col items-center gap-6 max-w-5xl mx-auto px-4 w-full">
      {/* Header with progress */}
      <div className="w-full flex items-center justify-between">
        <Button variant="ghost" size="sm" onClick={onExit}>
          <X className="h-4 w-4 mr-2" />
          Salir
        </Button>
        <div className="flex items-center gap-4">
          <span className="text-sm text-muted-foreground">
            {currentIndex + 1} / {questions.length}
          </span>
          <div className="flex items-center gap-2 text-xs text-muted-foreground">
            <span className="text-green-500">{answeredCount} respondidas</span>
            <span className="text-yellow-500">{skippedCount} omitidas</span>
          </div>
        </div>
      </div>

      {/* Progress bar */}
      <div className="w-full h-2 bg-muted rounded-full overflow-hidden">
        <motion.div
          className="h-full bg-primary"
          initial={{ width: 0 }}
          animate={{ width: `${progress}%` }}
          transition={{ duration: 0.3 }}
        />
      </div>

      {/* Card container */}
      <div className="w-full relative min-h-[550px]">
        <AnimatePresence mode="wait" custom={direction}>
          <motion.div
            key={currentQuestion.id}
            custom={direction}
            variants={cardVariants}
            initial="enter"
            animate="center"
            exit="exit"
            transition={{
              x: { type: "spring", stiffness: 300, damping: 30 },
              opacity: { duration: 0.2 },
            }}
            className="absolute w-full"
          >
            <div className="rounded-2xl border-2 border-primary/20 bg-card p-12 shadow-xl min-h-[500px] flex flex-col">
              {/* Question header */}
              <div className="flex items-center gap-3 mb-4">
                <span className="inline-flex items-center rounded-full bg-primary/10 px-3 py-1 text-sm font-medium text-primary">
                  {getFieldTypeLabel(currentQuestion.fieldType)}
                </span>
                {(currentQuestion as { isRequired?: boolean }).isRequired !== false ? (
                  <span className="inline-flex items-center rounded-full bg-red-500/10 px-2 py-0.5 text-xs font-medium text-red-500">
                    Requerido
                  </span>
                ) : (
                  <span className="inline-flex items-center rounded-full bg-gray-500/10 px-2 py-0.5 text-xs font-medium text-gray-500">
                    Opcional
                  </span>
                )}
                {currentQuestion.status === FormQuestionStatus.Answered && (
                  <span className="inline-flex items-center rounded-full bg-green-500/10 px-2 py-0.5 text-xs font-medium text-green-500">
                    Ya respondida
                  </span>
                )}
              </div>

              {/* Question text */}
              <h2 className="text-2xl font-semibold mb-4 text-foreground leading-relaxed">
                {currentQuestion.questionText}
              </h2>

              {/* Applied Jobs related to this question */}
              {(currentQuestion as { appliedJobs?: { id: string; jobTitle?: string; company?: string }[] }).appliedJobs &&
                (currentQuestion as { appliedJobs?: { id: string; jobTitle?: string; company?: string }[] }).appliedJobs!.length > 0 && (
                <div className="mb-6">
                  <p className="text-xs text-muted-foreground mb-2">
                    Relacionada con:
                  </p>
                  <div className="flex flex-wrap gap-2">
                    {(currentQuestion as { appliedJobs?: { id: string; jobTitle?: string; company?: string }[] }).appliedJobs!.slice(0, 3).map((job) => (
                      <a
                        key={job.id}
                        href={`/applied-jobs/${job.id}`}
                        target="_blank"
                        rel="noopener noreferrer"
                        className="inline-flex items-center gap-1 rounded-lg bg-muted px-2 py-1 text-xs hover:bg-muted/80 transition-colors"
                      >
                        <ExternalLink className="h-3 w-3" />
                        {job.jobTitle || job.company || "Sin titulo"}
                      </a>
                    ))}
                    {(currentQuestion as { appliedJobs?: { id: string; jobTitle?: string; company?: string }[] }).appliedJobs!.length > 3 && (
                      <span className="inline-flex items-center rounded-lg bg-muted px-2 py-1 text-xs text-muted-foreground">
                        +{(currentQuestion as { appliedJobs?: { id: string; jobTitle?: string; company?: string }[] }).appliedJobs!.length - 3} mas
                      </span>
                    )}
                  </div>
                </div>
              )}

              {/* Answer input */}
              <div className="space-y-6 flex-1 flex flex-col justify-center">
                {currentQuestion.options && currentQuestion.options.length > 0 ? (
                  <SimpleSelect
                    options={currentQuestion.options.map((opt) => ({
                      value: opt,
                      label: opt,
                    }))}
                    value={answer}
                    onChange={setAnswer}
                    placeholder="Seleccionar respuesta..."
                  />
                ) : (
                  <div className="space-y-3">
                    <textarea
                      rows={2}
                      value={answer}
                      onChange={(e) => setAnswer(e.target.value)}
                      className="w-full rounded-xl border-2 border-border bg-input px-5 py-4 text-xl text-foreground placeholder:text-muted-foreground focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30 transition-all resize-none"
                      placeholder="Escribe tu respuesta..."
                      autoFocus
                    />
                    {/* AI Answer Toolbar */}
                    <AnswerToolbar
                      answerText={answer}
                      questionText={currentQuestion.questionText || ""}
                      onAnswerChange={setAnswer}
                      disabled={saving}
                    />
                  </div>
                )}

                {/* Scope selector */}
                <div className="pt-2">
                  <label className="text-sm font-medium text-muted-foreground mb-2 block">
                    Alcance de la respuesta
                  </label>
                  <RadioGroup
                    options={scopeOptions}
                    value={scope}
                    onChange={setScope}
                    direction="horizontal"
                    size="sm"
                  />
                </div>
              </div>
            </div>
          </motion.div>
        </AnimatePresence>
      </div>

      {/* Navigation buttons */}
      <div className="flex items-center justify-center gap-4 w-full">
        <Button
          variant="outline"
          size="lg"
          onClick={goToPrevious}
          disabled={currentIndex === 0}
          className="w-32"
        >
          <ChevronLeft className="h-5 w-5 mr-1" />
          Anterior
        </Button>

        <Button
          variant="outline"
          size="lg"
          onClick={skipQuestion}
          className="w-32"
        >
          <SkipForward className="h-5 w-5 mr-1" />
          Omitir
        </Button>

        <Button
          size="lg"
          onClick={saveAndNext}
          disabled={saving || !answer.trim()}
          className="w-40"
        >
          {saving ? (
            <Loader2 className="h-5 w-5 animate-spin mr-2" />
          ) : (
            <Check className="h-5 w-5 mr-2" />
          )}
          {isLastQuestion ? "Finalizar" : "Guardar"}
          {!isLastQuestion && <ChevronRight className="h-5 w-5 ml-1" />}
        </Button>
      </div>

      {/* Keyboard shortcuts hint */}
      <div className="flex items-center gap-6 text-xs text-muted-foreground">
        <div className="flex items-center gap-1">
          <Keyboard className="h-3 w-3" />
          <span>Atajos:</span>
        </div>
        <div className="flex items-center gap-1">
          <kbd className="px-1.5 py-0.5 bg-muted rounded text-[10px] font-mono">Enter</kbd>
          <span>Guardar</span>
        </div>
        <div className="flex items-center gap-1">
          <kbd className="px-1.5 py-0.5 bg-muted rounded text-[10px] font-mono">Esc</kbd>
          <span>Omitir</span>
        </div>
        <div className="flex items-center gap-1">
          <kbd className="px-1.5 py-0.5 bg-muted rounded text-[10px] font-mono">←</kbd>
          <kbd className="px-1.5 py-0.5 bg-muted rounded text-[10px] font-mono">→</kbd>
          <span>Navegar</span>
        </div>
      </div>
    </div>
  );
}
