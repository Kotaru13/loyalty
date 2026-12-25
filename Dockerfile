FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /s
COPY src/App/ .
RUN dotnet publish -c Release -o /out
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /out .
ENTRYPOINT ["dotnet","App.dll"]
