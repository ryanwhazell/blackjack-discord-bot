# Builds the bot into a small image that runs anywhere Docker does.
# Two stages: the first has the full .NET SDK to compile the code, the second only the runtime
# needed to run it, so the final image stays small and doesn't ship compilers or source code.

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Copy only the files that decide which packages are needed, then restore. Docker caches each step,
# so as long as these files don't change, later builds skip the slow package download.
COPY global.json Directory.Build.props ./
COPY src/Blackjack.Core/Blackjack.Core.csproj src/Blackjack.Core/
COPY src/Blackjack.Data/Blackjack.Data.csproj src/Blackjack.Data/
COPY src/Blackjack.Bot/Blackjack.Bot.csproj src/Blackjack.Bot/
RUN dotnet restore src/Blackjack.Bot/Blackjack.Bot.csproj

COPY src/ src/
RUN dotnet publish src/Blackjack.Bot/Blackjack.Bot.csproj --configuration Release --no-restore --output /app


FROM mcr.microsoft.com/dotnet/runtime:11.0
WORKDIR /app

# The database lives in /data, which is mounted as a volume, so it survives new versions of the image.
# The folder belongs to the image's built-in non-root user, which the bot runs as.
RUN mkdir /data && chown "$APP_UID" /data
ENV ConnectionStrings__Blackjack="Data Source=/data/blackjack.db"

COPY --from=build /app .

USER $APP_UID
ENTRYPOINT ["dotnet", "Blackjack.Bot.dll"]
