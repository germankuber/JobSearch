import { useNavigate } from "react-router-dom";
import { ArrowLeft, Linkedin } from "lucide-react";
import { Button } from "@/shared/ui";

interface FeedProvider {
  id: string;
  name: string;
  description: string;
  route: string;
  icon: React.ReactNode;
}

const FEED_PROVIDERS: FeedProvider[] = [
  {
    id: "linkedin-feed",
    name: "LinkedIn Feed",
    description: "Automatiza interacciones en tu feed de LinkedIn",
    route: "/configurations/new/linkedin-feed",
    icon: <Linkedin className="h-8 w-8" />,
  },
  {
    id: "twitter-feed",
    name: "Twitter/X Feed",
    description: "Automatiza interacciones en tu feed de Twitter/X",
    route: "/configurations/new/twitter-feed",
    icon: (
      <svg className="h-8 w-8" viewBox="0 0 24 24" fill="currentColor">
        <path d="M18.244 2.25h3.308l-7.227 8.26 8.502 11.24H16.17l-5.214-6.817L4.99 21.75H1.68l7.73-8.835L1.254 2.25H8.08l4.713 6.231zm-1.161 17.52h1.833L7.084 4.126H5.117z" />
      </svg>
    ),
  },
];

export function SelectFeedProviderPage() {
  const navigate = useNavigate();

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center gap-4">
        <Button variant="ghost" size="icon" onClick={() => navigate("/feeds")}>
          <ArrowLeft className="h-4 w-4" />
        </Button>
        <div>
          <h1 className="text-2xl font-bold">Seleccionar Proveedor de Feed</h1>
          <p className="text-sm text-muted-foreground">
            Elige el tipo de feed que deseas configurar
          </p>
        </div>
      </div>

      <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
        {FEED_PROVIDERS.map((provider) => (
          <button
            key={provider.id}
            onClick={() => navigate(provider.route)}
            className="flex flex-col items-center gap-4 rounded-xl border bg-card p-6 transition-colors hover:bg-accent hover:text-accent-foreground cursor-pointer"
          >
            <div className="flex h-16 w-16 items-center justify-center rounded-full bg-primary/20 text-primary">
              {provider.icon}
            </div>
            <div className="text-center">
              <h3 className="text-lg font-semibold">{provider.name}</h3>
              <p className="text-sm text-muted-foreground">
                {provider.description}
              </p>
            </div>
          </button>
        ))}
      </div>
    </div>
  );
}
