declare module '*.module.css';

interface Window {
  Newsarr: {
    apiKey: string;
    apiRoot: string;
    instanceName: string;
    theme: string;
    urlBase: string;
    version: string;
    isProduction: boolean;
  };
}

interface ImportMeta {
  glob: (pattern: string, options: { eager: true }) => unknown;
}
