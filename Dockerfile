
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src


COPY *.csproj ./
RUN dotnet restore


COPY . .
RUN dotnet publish -c Release -o /out


FROM mcr.microsoft.com/dotnet/runtime:9.0
WORKDIR /app


COPY --from=build /out ./


COPY Views ./Views
COPY wwwroot ./wwwroot


ENV HTTP_PREFIXES="http://*:8080/"

ENV AUTH_SECRET="change-me"
ENV ADMIN_EMAIL="admin@demo.local"
ENV ADMIN_PASS="admin"

ENV PG_CS="Host=postgres;Port=5432;Database=travellite;Username=postgres;Password=postgres"

EXPOSE 8080
ENTRYPOINT ["dotnet","semestrovka.dll"]
