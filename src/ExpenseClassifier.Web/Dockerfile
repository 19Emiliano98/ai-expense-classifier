FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/ExpenseClassifier.Web/ExpenseClassifier.Web.csproj src/ExpenseClassifier.Web/
RUN dotnet restore src/ExpenseClassifier.Web/ExpenseClassifier.Web.csproj

COPY src/ExpenseClassifier.Web/ src/ExpenseClassifier.Web/
RUN dotnet publish src/ExpenseClassifier.Web/ExpenseClassifier.Web.csproj \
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
ENTRYPOINT ["dotnet", "ExpenseClassifier.Web.dll"]
