# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj files and restore
COPY ["src/RemoteControl.Core/RemoteControl.Core.csproj", "src/RemoteControl.Core/"]
COPY ["src/RemoteControl.Signaling/RemoteControl.Signaling.csproj", "src/RemoteControl.Signaling/"]
RUN dotnet restore "src/RemoteControl.Signaling/RemoteControl.Signaling.csproj"

# Copy source code and build
COPY src/ src/
WORKDIR "/src/src/RemoteControl.Signaling"
RUN dotnet publish "RemoteControl.Signaling.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime Stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:10000
ENV DOTNET_USE_POLLING_FILE_WATCHER=1
ENV ASPNETCORE_hostBuilder__reloadConfigOnChange=false
EXPOSE 10000

ENTRYPOINT ["dotnet", "RemoteControl.Signaling.dll"]
