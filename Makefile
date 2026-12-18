# ERP_net_23 single-command developer interface.
# Windows users without GNU make can run the equivalent commands listed in README.md.

.PHONY: install build run test lint

install:
	dotnet restore Erp.slnx
	cd web && npm ci
	cd e2e && npm ci && npx playwright install chromium

build:
	dotnet build Erp.slnx

run:
	docker compose up -d mssql
	dotnet run --project src/Erp.Api

test:
	dotnet test Erp.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage" --results-directory artifacts/coverage
	cd web && npm test -- --watch=false --coverage
	cd e2e && npx playwright test

lint:
	dotnet format Erp.slnx --verify-no-changes
	cd web && npm run lint
	cd web && npm run format:check
	cd e2e && npm run lint
	cd e2e && npm run format:check
