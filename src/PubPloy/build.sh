#!/bin/bash
# build.sh - Cross-platform build script

echo "Building Publisher and Deployer applications..."

# Create output directory
mkdir -p dist

# Build Publisher for multiple platforms
echo "Building Publisher..."
dotnet publish Publisher/Publisher.csproj -c Release -r win-x64 --self-contained -o dist/Publisher/win-x64
dotnet publish Publisher/Publisher.csproj -c Release -r linux-x64 --self-contained -o dist/Publisher/linux-x64
dotnet publish Publisher/Publisher.csproj -c Release -r osx-x64 --self-contained -o dist/Publisher/osx-x64

# Build Deployer for multiple platforms
echo "Building Deployer..."
dotnet publish Deployer/Deployer.csproj -c Release -r win-x64 --self-contained -o dist/Deployer/win-x64
dotnet publish Deployer/Deployer.csproj -c Release -r linux-x64 --self-contained -o dist/Deployer/linux-x64
dotnet publish Deployer/Deployer.csproj -c Release -r osx-x64 --self-contained -o dist/Deployer/osx-x64

echo "Build completed! Applications available in dist/ directory"
