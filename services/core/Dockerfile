FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS sdk
WORKDIR /src
# o restore vem antes da cópia do código para aproveitar o cache de camadas
COPY Core/Core.csproj Core/
RUN dotnet restore Core/Core.csproj
COPY Core/ Core/
RUN dotnet publish Core/Core.csproj -c Release --no-restore -o /publicado

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=sdk /publicado ./
USER app
ENTRYPOINT ["dotnet", "Core.dll"]
