.PHONY: help backend frontend proxy migrations build test clean

# Default target
help:
	@echo "JobSearch - Available Commands:"
	@echo ""
	@echo "  make backend      - Run the backend API"
	@echo "  make frontend     - Run the frontend dev server"
	@echo "  make proxy        - Generate TypeScript API client from Swagger"
	@echo "  make migrations   - Apply pending database migrations"
	@echo "  make build        - Build both backend and frontend"
	@echo "  make test         - Run backend tests"
	@echo "  make clean        - Clean build artifacts"
	@echo ""
	@echo "Combined commands:"
	@echo "  make dev          - Run backend and frontend in parallel (requires tmux)"
	@echo "  make refresh      - Apply migrations, build backend, generate proxy"
	@echo ""

# Backend commands
backend:
	cd apps/backend && dotnet run --project src/JobSearch.Api

backend-build:
	cd apps/backend && dotnet build JobSearch.slnx

# Frontend commands
frontend:
	cd apps/frontend && pnpm dev

frontend-build:
	cd apps/frontend && pnpm build

frontend-check:
	cd apps/frontend && pnpm check

# Generate TypeScript API client
proxy:
	nswag run apps/backend/nswag.json

# Database migrations
migrations:
	cd apps/backend && dotnet ef database update --project JobSearch.Data --startup-project src/JobSearch.Api

migrations-add:
	@read -p "Migration name: " name; \
	cd apps/backend && dotnet ef migrations add $$name --project JobSearch.Data --startup-project src/JobSearch.Api

# Combined commands
build: backend-build frontend-build

test:
	cd apps/backend && dotnet test JobSearch.slnx

# Refresh - typical workflow after backend changes
refresh: migrations backend-build proxy frontend-check
	@echo "Done! Backend built, migrations applied, proxy generated, frontend checked."

# Clean build artifacts
clean:
	cd apps/backend && dotnet clean JobSearch.slnx
	cd apps/frontend && rm -rf dist node_modules/.vite

# Development - run both servers (requires tmux)
dev:
	@if command -v tmux &> /dev/null; then \
		tmux new-session -d -s jobsearch 'make backend' \; \
			split-window -h 'make frontend' \; \
			attach; \
	else \
		echo "tmux not installed. Run 'make backend' and 'make frontend' in separate terminals."; \
	fi
