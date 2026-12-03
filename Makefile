# SkiaDrawing - build, test, pack and publish to nuget.org
#
# Publishing requires an API key in the environment (never commit it):
#   export NUGET_API_KEY=...
#   make publish

PROJECT      := SkiaDrawing/SkiaDrawing.csproj
TESTS        := SkiaDrawing-Tests/SkiaDrawing-Tests.csproj
CONFIG       ?= Release
ARTIFACTS    := artifacts
NUGET_SOURCE ?= https://api.nuget.org/v3/index.json

# Package version, read from the csproj <Version> element.
VERSION := $(shell sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' $(PROJECT) | head -n1)
PACKAGE := $(ARTIFACTS)/SkiaDrawing.$(VERSION).nupkg

.DEFAULT_GOAL := help
.PHONY: help restore build test pack publish tag clean version

help: ## Show this help
	@grep -E '^[a-zA-Z_-]+:.*?## ' $(MAKEFILE_LIST) | awk 'BEGIN {FS = ":.*?## "}; {printf "  %-10s %s\n", $$1, $$2}'

version: ## Print the package version
	@echo $(VERSION)

restore: ## Restore NuGet dependencies
	dotnet restore SkiaDrawing.sln

build: restore ## Build the solution
	dotnet build SkiaDrawing.sln -c $(CONFIG) --no-restore

test: build ## Run the unit tests
	dotnet test $(TESTS) -c $(CONFIG) --no-build

pack: test ## Create the .nupkg (and symbols) in ./artifacts
	rm -rf $(ARTIFACTS)
	dotnet pack $(PROJECT) -c $(CONFIG) --no-build -o $(ARTIFACTS)
	@test -f $(PACKAGE) || { echo "Package $(PACKAGE) was not created"; exit 1; }
	@echo "Created $(PACKAGE)"

publish: pack ## Push the package to nuget.org (needs NUGET_API_KEY)
	@test -n "$$NUGET_API_KEY" || { echo "NUGET_API_KEY is not set"; exit 1; }
	dotnet nuget push $(PACKAGE) --api-key "$$NUGET_API_KEY" --source $(NUGET_SOURCE) --skip-duplicate

tag: ## Create and push the Releases/<version> git tag
	git tag Releases/$(VERSION)
	git push origin Releases/$(VERSION)

clean: ## Remove build outputs (also deletes stale bin/ and obj/, e.g. after copying the checkout)
	rm -rf $(ARTIFACTS) SkiaDrawing/bin SkiaDrawing/obj SkiaDrawing-Tests/bin SkiaDrawing-Tests/obj
