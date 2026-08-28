# Use the .NET 10 SDK image
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["TicketApp.Server.csproj", "."]
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app

# Use the .NET 10 Runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "TicketApp.Server.dll"]