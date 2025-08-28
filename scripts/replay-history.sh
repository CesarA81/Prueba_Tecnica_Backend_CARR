#!/usr/bin/env bash
set -euo pipefail
git init
git config user.name "César Augusto Ramírez"
git config user.email "cesaraugustoramirez81@gmail.com"
git checkout -b main
git checkout -b develop
git add .
git commit -m "chore: estructura base (services, compose, README)"
git checkout -b feature/products-crud
git add src/ProductsService tests/Unit/Products* docs/postman/collection.json
git commit -m "feat(products): endpoints create/get/list y pruebas básicas"
git checkout develop && git merge --no-ff feature/products-crud -m "merge: products CRUD"
git branch -d feature/products-crud
git checkout -b feature/inventory-purchase
git add src/InventoryService tests/Unit/Inventory* 
git commit -m "feat(inventory): stock get/put y purchase con descuento"
git add tests/Integration
git commit -m "test(integration): smoke /health products e inventory"
git checkout develop && git merge --no-ff feature/inventory-purchase -m "merge: inventory + purchase"
git branch -d feature/inventory-purchase
git checkout -b release/v1.0.0
git commit --allow-empty -m "chore(release): notas v1.0.0"
git checkout main && git merge --no-ff release/v1.0.0 -m "release: v1.0.0"
git tag v1.0.0
git checkout develop && git merge --no-ff release/v1.0.0
git branch -d release/v1.0.0
