.PHONY: up down logs build test lint ps

up:
	docker compose up -d --build

down:
	docker compose down

logs:
	docker compose logs -f --tail=100

ps:
	docker compose ps

build-api:
	dotnet build backend/Nordent.Api/Nordent.Api.csproj

test-api:
	dotnet test backend/Nordent.Api/Nordent.Api.csproj

lint-web:
	cd frontend && bun x nuxt typecheck
