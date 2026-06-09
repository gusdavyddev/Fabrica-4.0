# Modelos 3D recomendados (grua + reatores)

Formato ideal para Unity: **FBX** ou **GLB** (Sketchfab exporta os dois).

## Grua / guindaste (centro da planta)

| Prioridade | Modelo | Polígonos | Licença | Link |
|------------|--------|-----------|---------|------|
| **1ª (VR)** | Tower crane KB-403 (modular: torre + lança) | ~26k | CC BY | https://sketchfab.com/3d-models/tower-crane-kb-403-de60b48593d04916b69310a11b4cacf3 |
| **2ª (leve)** | Tower Crane (CadNav) | ~2,3k | Grátis* | https://www.cadnav.com/3d-models/model-54448.html |
| **3ª (detalhe)** | Tower Crane (Chamod1999) | ~32k | CC BY | https://sketchfab.com/3d-models/tower-crane-49851dc7a51b43bda6aea06856c26a85 |
| Alternativa | Realistic Tower Crane | médio | Royalty Free | https://www.cgtrader.com/free-3d-models/industrial/industrial-machine/realistic-tower-crane-3d-model-with-detailed-components |

\* CadNav: verificar termos no site; uso típico em projetos 3D.

**Sugestão:** KB-403 no Sketchfab — partes separadas facilitam girar a lança e mover o gancho no gêmeo digital.

### Download no Sketchfab

1. Abra o link → **Download 3D Model**
2. Formato: **FBX** (.fbx) ou **glTF** (.glb)
3. Salve o `.zip` em: `Unity_GemeoGrua/Assets/Models/Grua/` ou `Reator/`

### Extrair (obrigatório)

A Unity **não importa ZIP**. Extraia os arquivos:

1. **Silo:** extraia o zip → dentro de `source/` está `Silo.fbx`
2. **KB-403:** extraia o zip → dentro de `source/` há `kb_403.7z` → extraia de novo → `kb_403.fbx`

Os FBX já foram copiados para:

- `Assets/Models/Grua/kb_403.fbx`
- `Assets/Models/Reator/Silo.fbx`

Texturas da grua: `Assets/Models/Grua/Textures/`

Créditos: ver `Docs/CREDITOS_3D.md`

---

## Reatores = tonéis / tanques grandes (círculo)

Tonéis de 200 L são pequenos para “reator químico”. Melhor usar **silo / tanque vertical** e escalar para ~4–6 m de diâmetro.

| Prioridade | Modelo | Polígonos | Licença | Link |
|------------|--------|-----------|---------|------|
| **1ª** | Low Poly Silo | ~7k | CC BY | https://sketchfab.com/3d-models/low-poly-silo-a7814afddf2b4736a65e551a4e8ff1ed |
| **2ª** | Chemical tank | ~8,7k | CC BY | https://sketchfab.com/3d-models/chemical-tank-63c001e74ff5402fbcf1338479c9c0c5 |
| **3ª** | Large Industrial Storage Tanks (vários tanques) | ~9,8k | CC BY | https://sketchfab.com/3d-models/large-industrial-storage-tanks-bd3ac97071104b64bc388a155b64f79e |
| Tonel clássico | Flammable 55 Gallon Drum (escalar 3–4×) | baixo | Royalty Free | https://www.cgtrader.com/free-3d-models/industrial/other/flammable-55-gallon-drum |

**Sugestão:** **Low Poly Silo** — um único prefab duplicado 12 vezes no layout relógio.

Salve em: `Unity_GemeoGrua/Assets/Models/Reator/`

---

## Licenças (CC Attribution)

Modelos **CC BY** no Sketchfab exigem **crédito ao autor** (README do projeto ou painel “Créditos” na cena).

Exemplo:

- Grua: Randonavt — Tower crane KB-403 (Sketchfab)
- Reator: CevoCreative — Low Poly Silo (Sketchfab)

---

## Importar no Unity

1. Copie `.fbx` para `Assets/Models/...`
2. Selecione o FBX → Inspector:
   - **Scale Factor**: ajuste até ~1 unidade = 1 metro (use um cubo 1×1×1 como referência)
   - **Generate Colliders**: opcional
3. Arraste o modelo para a cena → **Create Prefab**:
   - `Assets/Prefabs/Grua/Grua.prefab`
   - `Assets/Prefabs/Reator/Reator.prefab`
4. Selecione `GemeoDigital_Root` → componente **Planta Scene Builder**:
   - Arraste os prefabs em **Prefab Grua** e **Prefab Reator**
5. Menu **Gêmeo Digital → 2. Gerar planta na cena**

Se os campos estiverem vazios, a cena continua usando cilindros/cubos (como hoje).

---

## Escala sugerida (layout raio 22 m)

| Objeto | Escala aproximada |
|--------|-------------------|
| Silo / tanque | altura 5–8 m, diâmetro 4–5 m |
| Grua | torre ~15–25 m (proporcional aos tanques) |

Ajuste no prefab ou no `PlantaLayout` / `ReatorView` após o primeiro teste visual.

---

## Pilhas de metal (pontos de abastecimento)

| Prioridade | Modelo | Formato | Licença | Link |
|------------|--------|---------|---------|------|
| **1ª (instalado)** | Scrap Metal | GLTF | CC BY | https://sketchfab.com/3d-models/scrap-metal-ce3d5dd852bf404085720fd9f885573a |
| **2ª (leve)** | Scrap Metal Pile | FBX/GLTF | CC BY | https://sketchfab.com/3d-models/scrap-metal-pile-7afa036b345c4de3974713d28c58e283 |

### Instalação (GLTF do Sketchfab)

1. Baixe o zip no Sketchfab → coloque em `Assets/Models/Abastecimento/scrap_metal.zip`
2. O projeto usa o pacote **com.unity.cloud.gltfast** para importar `.gltf`
3. No Unity: **Gêmeo Digital → 6. Extrair zip e aplicar pilha nos pontos de abastecimento**

Ou com Unity fechado:

```powershell
cd Scripts
.\aplicar_pilha_metal.ps1
```

Arquivos extraídos: `Assets/Models/Abastecimento/ScrapMetal/scene.gltf`

Créditos: ver `Docs/CREDITOS_3D.md`
