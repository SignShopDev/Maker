"use client";

import { useState } from "react";
import { ValidationErrors } from "@/shared/components/forms/validation-errors";
import { Button } from "@/shared/components/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/shared/components/card";

export function ValidationErrorsDemo() {
  const [currentError, setCurrentError] = useState<any>(null);

  // Votre erreur exacte
  const fileRequiredError = {
    "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
    "title": "One or more validation errors occurred.",
    "status": 400,
    "errors": {
        "File": [
            "The File field is required."
        ]
    },
    "traceId": "00-60a0e65f82cfc80b6e49f4089fab2bad-7838214a4b6ed0ee-00"
  };

  // Autres exemples d'erreurs
  const multipleFieldsError = {
    "title": "Validation failed",
    "status": 400,
    "errors": {
        "Email": ["The Email field is not a valid e-mail address."],
        "Password": ["The Password field is required."],
        "FirstName": ["The FirstName field is required."]
    }
  };

  const simpleStringError = "Une erreur simple sous forme de texte";

  const customError = {
    "message": "Erreur personnalisée avec message",
    "status": 500
  };

  return (
    <Card className="w-full max-w-2xl">
      <CardHeader>
        <CardTitle>Démonstration - Composant ValidationErrors</CardTitle>
      </CardHeader>
      <CardContent className="space-y-4">
        {/* Affichage de l'erreur actuelle */}
        <ValidationErrors 
          error={currentError} 
          onDismiss={() => setCurrentError(null)}
        />

        {/* Boutons pour tester différents types d'erreurs */}
        <div className="flex flex-wrap gap-2">
          <Button 
            onClick={() => setCurrentError(fileRequiredError)}
            variant="outline"
            size="sm"
          >
            Erreur "File Required" (Votre exemple)
          </Button>
          
          <Button 
            onClick={() => setCurrentError(multipleFieldsError)}
            variant="outline"
            size="sm"
          >
            Erreurs multiples
          </Button>
          
          <Button 
            onClick={() => setCurrentError(simpleStringError)}
            variant="outline"
            size="sm"
          >
            Erreur texte simple
          </Button>
          
          <Button 
            onClick={() => setCurrentError(customError)}
            variant="outline"
            size="sm"
          >
            Erreur personnalisée
          </Button>
          
          <Button 
            onClick={() => setCurrentError(null)}
            variant="outline"
            size="sm"
          >
            Effacer
          </Button>
        </div>

        {/* Informations sur l'erreur actuelle */}
        {currentError && (
          <div className="mt-4 p-3 bg-muted rounded text-sm">
            <strong>Erreur JSON :</strong>
            <pre className="mt-2 overflow-auto">
              {JSON.stringify(currentError, null, 2)}
            </pre>
          </div>
        )}

        {/* Aperçu de ce qui sera affiché */}
        <div className="text-sm text-muted-foreground">
          <p><strong>Votre erreur sera affichée comme :</strong></p>
          <p>"<strong>Fichier:</strong> Le champ Fichier est requis."</p>
        </div>
      </CardContent>
    </Card>
  );
}
