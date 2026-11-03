FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/ExpenseClassifier.Domain/ExpenseClassifier.Domain.csproj src/ExpenseClassifier.Domain/
COPY src/ExpenseClassifier.Application/ExpenseClassifier.Application.csproj src/ExpenseClassifier.Application/
COPY src/ExpenseClassifier.Infrastructure/ExpenseClassifier.Infrastructure.csproj src/ExpenseClassifier.Infrastructure/
COPY src/ExpenseClassifier.Api/ExpenseClassifier.Api.csproj src/ExpenseClassifier.Api/
RUN dotnet restore src/ExpenseClassifier.Api/ExpenseClassifier.Api.csproj

COPY src/ src/
RUN dotnet publish src/ExpenseClassifier.Api/ExpenseClassifier.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .

USER $APP_UID
ENTRYPOINT ["dotnet", "ExpenseClassifier.Api.dll"]
