FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy project file and restore dependencies
COPY ["AlAmwaj/AlAmwaj.csproj", "AlAmwaj/"]
RUN dotnet restore "AlAmwaj/AlAmwaj.csproj"

# Copy all source files and publish
COPY . .
WORKDIR "/src/AlAmwaj"
RUN dotnet publish "AlAmwaj.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:10000
EXPOSE 10000
ENTRYPOINT ["dotnet", "AlAmwaj.dll"]