@echo off
echo Building Publisher and Deployer applications...

REM Create output directory
if not exist dist mkdir dist

REM Build Publisher for multiple platforms
echo Building Publisher...
dotnet publish Publisher/Publisher.csproj -c Release -r win-x64 --self-contained -o dist/Publisher/win-x64
dotnet publish Publisher/Publisher.csproj -c Release -r linux-x64 --self-contained -o dist/Publisher/linux-x64

REM Build Deployer for multiple platforms
echo Building Deployer...
dotnet publish Deployer/Deployer.csproj -c Release -r win-x64 --self-contained -o dist/Deployer/win-x64
dotnet publish Deployer/Deployer.csproj -c Release -r linux-x64 --self-contained -o dist/Deployer/linux-x64

echo Build completed! Applications available in dist/ directory
pause