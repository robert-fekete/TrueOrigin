#!/bin/bash
echo "Creating bus folder"
mkdir -p /app/trueorigin/data/bus
chmod g+s /app/trueorigin/data/bus
chmod g+w /app/trueorigin/data/bus
setfacl -d -m g::rwX /app/trueorigin/data/bus
chmod o+w /app/trueorigin/data/bus
setfacl -d -m o::rwX /app/trueorigin/data/bus
