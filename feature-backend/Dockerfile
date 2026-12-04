FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app
COPY src/EnvDoctor.Api.csproj src/
RUN dotnet restore src/EnvDoctor.Api.csproj
COPY src/ src/
RUN dotnet publish src/EnvDoctor.Api.csproj -c Release -o /out --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
ENV ASPNETCORE_HTTP_PORTS=8080
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "EnvDoctor.Api.dll"]
