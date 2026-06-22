# The Blazor framework assets (blazor.web.js) are guaranteed via an explicit
# Microsoft.AspNetCore.App.Internal.Assets package reference in ChatApp.csproj.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore against only the project file first for better layer caching.
COPY src/ChatApp/ChatApp.csproj ChatApp/
RUN dotnet restore ChatApp/ChatApp.csproj

# Copy the full source and publish.
COPY src/ChatApp/ ChatApp/
RUN dotnet publish ChatApp/ChatApp.csproj -c Release -o /app --no-restore

# Guard: the Blazor Web framework script (blazor.web.js) must be present in the
# published wwwroot or the UI loses all interactivity (404 at runtime). Some .NET
# SDK servicing bands (e.g. 10.0.3xx) fail to restore Microsoft.AspNetCore.App.Internal.Assets
# and silently omit _framework assets, so we pin the build SDK above and fail fast here.
RUN test -f /app/wwwroot/_framework/blazor.web.js \
    || (echo 'FATAL: _framework/blazor.web.js missing from publish output' && ls -la /app/wwwroot/_framework 2>&1; exit 1)

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "ChatApp.dll"]
