# Usage: make migration name=MigrationName
migration:
	@if [ -z "$(name)" ]; then \
		echo "❌ You must provide a migration name: make migration name=YourMigrationName"; \
		exit 1; \
	fi
	dotnet ef migrations add $(name) --project JobSearch.Data/JobSearch.Data.csproj --startup-project src/JobSearch.Api/JobSearch.Api.csproj

# Usage: make update
update:
	dotnet ef database update --project JobSearch.Data/JobSearch.Data.csproj --startup-project src/JobSearch.Api/JobSearch.Api.csproj

# Usage: make db-reset
db-reset:
	@echo "⚠️  This will DROP and recreate the database!"
	@read -p "Are you sure? (y/N) " confirm && [ "$$confirm" = "y" ] || exit 1
	@echo "🗑️  Dropping database..."
	dotnet ef database drop --project JobSearch.Data/JobSearch.Data.csproj --startup-project src/JobSearch.Api/JobSearch.Api.csproj --force
	@echo "🔄 Running migrations..."
	@$(MAKE) update
	@echo "✅ Database reset complete!"

# Usage: make run
run:
	dotnet run --project src/JobSearch.Api/JobSearch.Api.csproj

# Usage: make build
build:
	dotnet build

# Usage: make docker-up
docker-up:
	docker-compose up -d

# Usage: make docker-down
docker-down:
	docker-compose down
