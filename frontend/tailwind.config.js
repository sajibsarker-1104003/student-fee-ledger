/** @type {import('tailwindcss').Config} */
export default {
  content: ['./index.html', './src/**/*.{ts,tsx}'],
  theme: {
    extend: {
      colors: {
        ink: '#1c2733',
        paper: '#f4f6f5',
        brand: { DEFAULT: '#0f6b5c', dark: '#0a4f44', soft: '#e1f0ec' },
        due: '#b4441f',
      },
      fontFamily: {
        sans: ['"Segoe UI"', 'system-ui', '-apple-system', 'Roboto', '"Noto Sans Bengali"', 'sans-serif'],
      },
    },
  },
  plugins: [],
};
