import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig(({ mode }) => {
    // Fallback to 'dist' if no env var is set
    const outDir = process.env.BUILD_PATH || 'dist'

    console.log("Vite mode:", mode);

    return {
        plugins: [react()],
        build: {
            outDir,
            emptyOutDir: true,
        },
    }
})