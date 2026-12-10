# Stage 1: build the API

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project files first, so the restore step is cached between builds
COPY Forma.Api/Forma.Api.csproj Forma.Api/
COPY Forma.Application/Forma.Application.csproj Forma.Application/
COPY Forma.Domain/Forma.Domain.csproj Forma.Domain/
COPY Forma.Infrastructure/Forma.Infrastructure.csproj Forma.Infrastructure/
RUN dotnet restore Forma.Api/Forma.Api.csproj

COPY . .
RUN dotnet publish Forma.Api/Forma.Api.csproj -c Release -o /app/publish --no-restore

# Stage 2: run the API
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Forma.Api.dll"]