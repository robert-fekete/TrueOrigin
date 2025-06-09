#!/bin/bash
echo "Creating symlink for the dashboard service wwwroot";
mkdir -p /app/trueorigin/services/trueorigin_service/wwwroot
ln -sfn /app/trueorigin/services/dashboard/bin /app/trueorigin/services/trueorigin_service/wwwroot/dashboard